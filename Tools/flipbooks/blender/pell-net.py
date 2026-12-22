"""flip-pell-net and flip-pell-bag: Pell's cast net (Cast Net, Presentation/Abilities/CastNet.cs), and pell-rope.png, the rope,
knot and cork the game draws the big net over the board with (BoardFx.Net.cs).

A round net of knots and ropes, simulated here (points and springs): it leaves his hand bunched and spinning, the corks on its
rim pull it open, it slaps round the boss (a ball the ropes cannot enter), and the drawstring closes it. The bag is the same net
round one gem, its rim drawn together under it.

    python pell-net.py sim                       moves the ropes and saves one file a frame (raw folder)
    blender -b --python pell-net.py -- render    draws them (straight alpha)
    python pell-net.py pack                      cuts the cells and writes the game pictures
"""
import math, os, sys
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
RAW = os.path.join(os.path.expanduser("~"), "Documents", "heroes-art-raw", "vfx-3", "pell-net")
OUT = os.path.join(HERE, "..", "..", "..", "Assets", "Heroes", "Resources", "VFX")
NET = dict(cell=208, cols=4, view=2.7, rope=0.021, frames=12)
BAG = dict(cell=136, cols=4, view=2.76, rope=0.038, frames=8)


def topology(spokes, rings):
    """Diamonds: a knot ties to the two half a step away on the next ring. Ring 0 is the horn in the middle."""
    idx = lambda r, k: r * spokes + k % spokes
    links = [(idx(0, k), idx(0, k + 1)) for k in range(spokes)]
    for r in range(rings - 1):
        for k in range(spokes): links += [(idx(r, k), idx(r + 1, k)), (idx(r, k), idx(r + 1, k + (1 if r % 2 else -1)))]
    links += [(idx(rings - 1, k), idx(rings - 1, k + 1)) for k in range(spokes)]
    return np.array(links)


def flat(spokes, rings, inner, outer):
    p = np.zeros((rings * spokes, 3))
    for r in range(rings):
        R = inner + (outer - inner) * r / (rings - 1)
        for k in range(spokes):
            a = 2 * math.pi * (k + 0.5 * (r % 2)) / spokes; p[r * spokes + k] = (R * math.cos(a), 0, R * math.sin(a))
    return p


def settle(p, w, links, rest, n, ball, slack):
    for _ in range(n):
        d = p[links[:, 1]] - p[links[:, 0]]; L = np.linalg.norm(d, axis=1); over = np.where(L > rest, L - rest, np.where(L < rest * slack, L - rest * slack, 0))
        ww = w[links[:, 0]] + w[links[:, 1]]; c = (d / np.maximum(L, 1e-6)[:, None]) * (over / ww)[:, None] * 0.5
        mv = np.zeros_like(p); cnt = np.zeros(len(p)); np.add.at(mv, links[:, 0], c * w[links[:, 0]][:, None]); np.add.at(mv, links[:, 1], -c * w[links[:, 1]][:, None])
        p += mv * 1.25
        if ball is not None:
            q = p - ball[0]; q = q / ball[1]; R = np.linalg.norm(q, axis=1); inside = R < 1; p[inside] = ball[0] + (q[inside] / np.maximum(R[inside], 1e-6)[:, None]) * ball[1]
    return p


def sim_net():
    """The net flies away from us along +y at a ball standing for the boss."""
    S, R = 20, 7; links = topology(S, R); p = flat(S, R, 0.12, 1.25); rest = np.linalg.norm(p[links[:, 1]] - p[links[:, 0]], axis=1); rng = np.random.default_rng(3)
    rad = np.linalg.norm(p, axis=1); ring = np.arange(len(p)) // S; w = np.where(ring == R - 1, 0.35, 1.0)
    # bunched: folded into a loose, twisted rope with the rim trailing under it
    a = np.arctan2(p[:, 2], p[:, 0]) + rad * 1.6; r0 = 0.05 + 0.09 * rad + 0.05 * rng.random(len(p))
    p = np.stack([r0 * np.cos(a), -0.25 * rad, r0 * np.sin(a) - 0.25 * rad + 0.15], 1); v = np.zeros_like(p)
    out = np.stack([np.cos(a), 0 * a, np.sin(a)], 1); spin = np.stack([-np.sin(a), 0 * a, np.cos(a)], 1); lump = 1 + 0.22 * np.sin(3 * a + 1) + 0.12 * np.sin(5 * a)
    v += out * (rad * 5.4 * lump)[:, None] + spin * (rad * 3.4)[:, None]; v[:, 2] += 0.5 * rad
    dt = 1 / 240; prev = p - v * dt; got = []; T = 0
    for f in range(1, 53):
        for _ in range(4):
            T += dt * 1.0; late = T > 0.115
            acc = np.zeros_like(p); acc[:, 2] -= 1.6; acc[:, 1] += np.where(ring == R - 1, 7.0, 2.0) * (1 if late else 0.4)
            drag = 0.996 if not late else 0.985
            if T > 0.145:   # the drawstring: the rim runs in behind the ball
                k = min(1, (T - 0.145) / 0.07); to = np.stack([-p[:, 0], 0.62 - p[:, 1], -0.12 - p[:, 2]], 1); acc += to * np.where(ring == R - 1, 260 * k, np.where(ring == R - 2, 60 * k, 0))[:, None]
            vel = (p - prev) * drag; prev = p.copy(); p = p + vel + acc * dt * dt
            ball = (np.array([0, 0.42, 0.0]), np.array([0.66, 0.42, 0.78])) if T > 0.09 else None
            p = settle(p, w, links, rest, 14, ball, 0.35)
        got.append(p.copy())
    # sim frames kept: quick while it opens, every one as it slaps shut
    keep = [0, 1, 3, 5, 7, 9, 11, 13, 15, 17, 20, 30]
    return [got[i] for i in keep], links, S, R


def sim_bag():
    """Hung over one gem from its top like a sack, then the rim is drawn together under it."""
    S, R = 14, 7; links = topology(S, R); p0 = flat(S, R, 0.12, 2.75); rest = np.linalg.norm(p0[links[:, 1]] - p0[links[:, 0]], axis=1); ring = np.arange(len(p0)) // S; w = np.where(ring == R - 1, 0.5, np.where(ring == 0, 0.05, 1.0))
    a = np.arctan2(p0[:, 2], p0[:, 0]); rad = np.linalg.norm(p0, axis=1); th = np.minimum(rad, 1.45); down = rad - th; tip = 0.42   # the horn leans to us
    q = np.stack([1.06 * np.sin(th) * np.cos(a) * (1 + 0.16 * down), 1.06 * np.sin(th) * np.sin(a) * (1 + 0.16 * down), 1.06 * np.cos(th) - down * 0.72], 1)
    p = np.stack([q[:, 0], q[:, 1] * math.cos(tip) - q[:, 2] * math.sin(tip) * np.clip(q[:, 2] + 0.4, 0, 1), q[:, 2] * np.where(q[:, 2] > 0, math.cos(tip), 1) + q[:, 1] * math.sin(tip) * np.clip(q[:, 2] + 0.4, 0, 1)], 1); home = p.copy()
    prev = p.copy(); dt = 1 / 240; got = [p.copy()]; T = 0
    for f in range(40):
        for _ in range(4):
            T += dt; k = min(1, T / 0.09); acc = np.zeros_like(p); to = np.stack([-p[:, 0], -0.10 - p[:, 1], -1.10 - p[:, 2]], 1)
            acc += to * np.where(ring == R - 1, 520 * k, np.where(ring == R - 2, 60 * k, 0))[:, None]; acc += (home - p) * np.where(ring < 2, 900, np.where(ring < 4, 60, 0))[:, None]
            vel = (p - prev) * 0.965; prev = p.copy(); p = p + vel + acc * dt * dt
            p = settle(p, w, links, rest, 14, (np.zeros(3), np.array([0.97, 0.97, 0.97])), 0.25)
        got.append(p.copy())
    return [got[i] for i in [0, 4, 7, 10, 13, 17, 23, 39]], links, S, R


def sim():
    os.makedirs(RAW, exist_ok=True)
    for name, fn in (("net", sim_net), ("bag", sim_bag)):
        frames, links, S, R = fn(); np.savez(os.path.join(RAW, name + ".npz"), p=np.array(frames), links=links, S=S, R=R)
        for i, p in enumerate(frames): print(name, i, "wide", round(np.ptp(p[:, 0]), 2), "high", round(np.ptp(p[:, 2]), 2), "z", round(p[:, 2].min(), 2), round(p[:, 2].max(), 2))


# ---------------------------------------------------------------- drawing

def tube(pts, r, sides=8, twist=0.0):
    """A rope along these points; uv.x runs round it and uv.y along it in rope widths, for the strands."""
    pts = np.asarray(pts, float); n = len(pts); d = np.gradient(pts, axis=0); d /= np.maximum(np.linalg.norm(d, axis=1), 1e-9)[:, None]
    up = np.where(abs(d[:, 1:2]) < 0.9, [[0, 1, 0]], [[1, 0, 0]]); a = np.cross(d, up); a /= np.maximum(np.linalg.norm(a, axis=1), 1e-9)[:, None]; b = np.cross(d, a)
    s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))]) / r; V = []; U = []
    for i in range(n):
        for k in range(sides):
            t = 2 * math.pi * k / sides; V.append(pts[i] + r * (math.cos(t) * a[i] + math.sin(t) * b[i])); U.append((k / sides, s[i]))
    F = [(i * sides + k, i * sides + (k + 1) % sides, (i + 1) * sides + (k + 1) % sides, (i + 1) * sides + k) for i in range(n - 1) for k in range(sides)]
    return np.array(V), F, U


def rope_mat(dark=(0.012, 0.10, 0.30), mid=(0.10, 0.50, 0.78), light=(0.62, 0.94, 1.0), top=(1, 1, 0.96)):
    import bpy
    m = bpy.data.materials.new("rope"); m.use_nodes = True; nt = m.node_tree; N, L = nt.nodes, nt.links; N.clear()
    geo = N.new("ShaderNodeNewGeometry"); at = N.new("ShaderNodeAttribute"); at.attribute_name = "strand"
    dot = N.new("ShaderNodeVectorMath"); dot.operation = "DOT_PRODUCT"; dot.inputs[1].default_value = (-0.38, -0.55, 0.74); L.new(geo.outputs["Normal"], dot.inputs[0])
    mix = N.new("ShaderNodeMath"); mix.operation = "MULTIPLY_ADD"; mix.inputs[1].default_value = 0.62; L.new(dot.outputs["Value"], mix.inputs[0]); L.new(at.outputs["Fac"], mix.inputs[2])
    ramp = N.new("ShaderNodeValToRGB"); cr = ramp.color_ramp; cr.elements[0].position = 0.05; cr.elements[0].color = (*dark, 1); cr.elements[1].position = 0.95; cr.elements[1].color = (*top, 1)
    for q, c in ((0.32, mid), (0.62, light)): e = cr.elements.new(q); e.color = (*c, 1)
    L.new(mix.outputs[0], ramp.inputs[0]); em = N.new("ShaderNodeEmission"); L.new(ramp.outputs[0], em.inputs[0]); o = N.new("ShaderNodeOutputMaterial"); L.new(em.outputs[0], o.inputs[0]); return m


def put(sc, name, V, F, U, mat):
    import bpy
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in V], [], F); me.shade_smooth(); me.materials.append(mat)
    if U is not None:
        # three strands laid round the rope: a slow screw of light and dark
        s = np.array([0.36 + 0.17 * math.sin(2 * math.pi * (u * 1 + v / 4.2)) for u, v in U], "f4"); at = me.attributes.new("strand", "FLOAT", "POINT"); at.data.foreach_set("value", s)
    o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); return o


def ball(sc, at, size, mat, stretch=(1, 1, 1)):
    import bpy
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, radius=size, location=tuple(at)); o = bpy.context.object; o.scale = stretch; me = o.data; me.shade_smooth(); me.materials.append(mat)
    a = me.attributes.new("strand", "FLOAT", "POINT"); a.data.foreach_set("value", np.full(len(me.vertices), 0.40, "f4")); return o


def scene(px, view):
    import bpy
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.engine = "BLENDER_EEVEE"; sc.render.film_transparent = True; sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x, sc.render.resolution_y = px; sc.render.image_settings.color_mode = "RGBA"; sc.eevee.taa_render_samples = 24
    cam = bpy.data.cameras.new("cam"); cam.type = "ORTHO"; cam.ortho_scale = view; co = bpy.data.objects.new("cam", cam); sc.collection.objects.link(co); sc.camera = co; co.location = (0, -8, 0); co.rotation_euler = (math.pi / 2, 0, 0); return sc


def smooth(chain, n=5):
    """A soft curve through the knots."""
    c = np.asarray(chain); q = np.vstack([2 * c[0] - c[1], c, 2 * c[-1] - c[-2]]); o = []
    for i in range(1, len(q) - 2):
        for t in np.linspace(0, 1, n, endpoint=False):
            a, b, d, e = q[i - 1], q[i], q[i + 1], q[i + 2]; o.append(0.5 * ((2 * b) + (d - a) * t + (2 * a - 5 * b + 4 * d - e) * t * t + (3 * b - a - 3 * d + e) * t ** 3))
    o.append(q[-2]); return np.array(o)


def render(which):
    import bpy
    os.makedirs(os.path.join(RAW, "render"), exist_ok=True); K = dict(net=NET, bag=BAG)
    for name in [w for w in which if w in K]:
        k = K[name]; z = np.load(os.path.join(RAW, name + ".npz")); S, R = int(z["S"]), int(z["R"])
        for f, p in enumerate(z["p"]):
            sc = scene((k["cell"] * 3, k["cell"] * 3), k["view"]); rope, cork, horn = rope_mat(), rope_mat((0.16, 0.055, 0.02), (0.50, 0.24, 0.09), (0.88, 0.60, 0.30), (1, 0.88, 0.62)), rope_mat((0.2, 0.22, 0.4), (0.62, 0.62, 0.72), (0.95, 0.92, 0.88), (1, 1, 1))
            if name == "bag": p = p.copy(); keep = lambda q: q[1] < 0.18 or q[2] < -1.0
            else: keep = lambda q: True
            # the two families of ropes run from the horn to the rim
            for way in (0, 1):
                for s0 in range(S):
                    ch = [p[s0]]; kk = s0
                    for r in range(R - 1): kk = kk + ((1 if r % 2 else 0) if way == 0 else (0 if r % 2 else -1)); ch.append(p[(r + 1) * S + kk % S])
                    cur = smooth(ch); run = []
                    for q in list(cur) + [None]:
                        if q is not None and keep(q): run.append(q); continue
                        if len(run) > 2: put(sc, "r", *tube(run, k["rope"], 7), rope)
                        run = []
            for r in (0, R - 1):
                ch = [p[r * S + i % S] for i in range(S + 1)]; cur = smooth(ch, 4); run = []
                for q in list(cur) + [None]:
                    if q is not None and keep(q): run.append(q); continue
                    if len(run) > 2: put(sc, "e", *tube(run, k["rope"] * 1.45, 8), rope)
                    run = []
            for i in range(S, S * (R - 1)):
                if keep(p[i]): ball(sc, p[i], k["rope"] * 1.55, rope)
            if name == "net":
                for i in range(0, S, 2): ball(sc, p[(R - 1) * S + i], 0.058, cork if i % 4 else horn, (1, 1, 1.25))
            else:
                # the neck: the drawn rim, and the end of the rope that pulls it down
                shut = min(1, f / 5); low = p[(R - 1) * S:].mean(0)
                if shut > 0.5: put(sc, "n", *tube([low + (0, -0.25, 0.10), low + (0, -0.3, -0.02), low + (0.01, -0.3, -0.16)], k["rope"] * 2.1 * shut, 9), rope)
            sc.render.filepath = os.path.join(RAW, "render", "%s-%02d.png" % (name, f)); bpy.ops.render.render(write_still=True); print("drawn", name, f)
    if "rope" in which: strip()


def strip():
    """pell-rope.png: a length of rope that repeats along x, and beside it a knot, a cork and a shell."""
    import bpy
    r = 0.36; turns = 4.2 * r   # one screw of the strands
    sc = scene((256, 64), turns * 2); put(sc, "r", *tube([(x, 0, 0) for x in np.linspace(-turns * 2, turns * 2, 60)], r, 24), rope_mat())
    sc.render.filepath = os.path.join(RAW, "render", "rope.png"); bpy.ops.render.render(write_still=True)
    for n, col in (("knot", None), ("cork", ((0.16, 0.055, 0.02), (0.50, 0.24, 0.09), (0.88, 0.60, 0.30), (1, 0.88, 0.62))), ("shell", ((0.2, 0.22, 0.4), (0.62, 0.62, 0.72), (0.95, 0.92, 0.88), (1, 1, 1)))):
        sc = scene((128, 128), 2.3); m = rope_mat(*col) if col else rope_mat()
        if n == "knot":
            t = np.linspace(0, 2 * math.pi, 90); put(sc, "k", *tube(np.stack([0.42 * (np.sin(t) + 1.3 * np.sin(2 * t)) * 0.75, 0.30 * np.sin(3 * t) - 0.2, 0.42 * (np.cos(t) - 1.3 * np.cos(2 * t)) * 0.75], 1), 0.30, 14), m); ball(sc, (0, 0.2, 0), 0.6, m)
        elif n == "cork": ball(sc, (0, 0, 0), 0.8, m, (0.86, 0.86, 1.12)); put(sc, "b", *tube([(0.72 * math.cos(a), 0.72 * math.sin(a), 0) for a in np.linspace(0, 2 * math.pi, 40)], 0.12, 10), rope_mat())
        else:
            for i in range(6): ball(sc, (0.10 * i - 0.2, 0, 0.62 - 0.27 * i), 0.62 - 0.095 * i, m, (1, 1, 0.55))
        sc.render.filepath = os.path.join(RAW, "render", n + ".png"); bpy.ops.render.render(write_still=True)


def pack():
    from PIL import Image, ImageFilter
    def cell(path, size, halo):
        """Scaled down, with a dark line of its own under the ropes so they read on any gem, and a soft sea glow round them."""
        im = Image.open(path).convert("RGBA"); a = np.asarray(im).astype("f4") / 255; pm = np.dstack([a[..., :3] * a[..., 3:], a[..., 3:]]); H, W = size[1], size[0]; f = im.width // W
        q = pm.reshape(H, f, W, f, 4).mean((1, 3)); al = q[..., 3]; pic = Image.fromarray((np.clip(al, 0, 1) * 255).astype("u1"))
        near = np.asarray(pic.filter(ImageFilter.GaussianBlur(1.2))).astype("f4") / 255; far = np.asarray(pic.filter(ImageFilter.GaussianBlur(4.5))).astype("f4") / 255
        glow = np.clip(near * 0.75 + far * 0.9, 0, 1) * halo; under = np.dstack([np.full_like(al, 0.10), np.full_like(al, 0.55), np.full_like(al, 0.95)]) * glow[..., None]
        out = q[..., :3] + under * (1 - al[..., None]); oa = al + glow * (1 - al); rgb = np.where(oa[..., None] > 0.003, out / np.maximum(oa[..., None], 0.003), 0.6)
        return Image.fromarray((np.clip(np.dstack([rgb, oa]), 0, 1) * 255 + 0.5).astype("u1"), "RGBA")
    for name, k in (("net", NET), ("bag", BAG)):
        c = k["cell"]; rows = k["frames"] // k["cols"]; sheet = Image.new("RGBA", (c * k["cols"], c * rows))
        for i in range(k["frames"]): sheet.paste(cell(os.path.join(RAW, "render", "%s-%02d.png" % (name, i)), (c, c), 0.5), ((i % k["cols"]) * c, (i // k["cols"]) * c))
        sheet.save(os.path.join(OUT, "flip-pell-%s.png" % name), optimize=True); check(sheet, name)
    atlas = Image.new("RGBA", (256, 128)); atlas.paste(Image.open(os.path.join(RAW, "render", "rope.png")).convert("RGBA").resize((256, 64), Image.LANCZOS), (0, 0))
    for i, n in enumerate(("knot", "cork", "shell")): atlas.paste(Image.open(os.path.join(RAW, "render", n + ".png")).convert("RGBA").resize((64, 64), Image.LANCZOS), (i * 64, 64))
    atlas.save(os.path.join(OUT, "pell-rope.png"), optimize=True); check(atlas, "rope")


def check(sheet, name):
    from PIL import Image
    bg = Image.new("RGBA", sheet.size, (52, 44, 66, 255)); bg.alpha_composite(sheet); bg.convert("RGB").save(os.path.join(RAW, "check-%s.png" % name)); print(name, sheet.size, round(sheet.size[0] * sheet.size[1] / 1048576, 2), "MB")


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    if args[0] == "sim": sim()
    elif args[0] == "render": render(args[1:] or ["net", "bag", "rope"])
    else: pack()
