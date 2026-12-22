"""flip-fang: Halda's pale eel, laid out straight from tail to snout (Presentation/Abilities/FangEel.cs bends it along its path).

A tube with a real eel's profile, a soft fin along its back and belly that runs in waves, a bronze ring behind the head and a
lamp held in its jaw. Frames 0 to 5 are a closed loop of the fins with the jaw shut on the lamp, 6 and 7 the jaw half and wide open.

    blender -b --python fang.py           renders the frames (straight alpha)
    python fang.py pack                   cuts the cells and writes the game sheet
"""
import math, os, sys

RAW = os.path.join(os.path.expanduser("~"), "Documents", "heroes-art-raw", "vfx-3", "fang")
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "Assets", "Heroes", "Resources", "VFX", "flip-fang.png")
CELL = (512, 80); VIEW = 6.4; COLS, ROWS = 2, 4; TAU = 2 * math.pi
JAW = [0.09, 0.09, 0.09, 0.09, 0.09, 0.09, 0.28, 0.46]


def lin(c): return tuple(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c)


def render():
    import bpy, numpy as np
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
    sc.render.engine = "BLENDER_EEVEE"; sc.render.film_transparent = True; sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x, sc.render.resolution_y = CELL[0] * 3, CELL[1] * 3; sc.render.image_settings.color_mode = "RGBA"
    sc.eevee.taa_render_samples = 16
    cam = bpy.data.cameras.new("cam"); cam.type = "ORTHO"; cam.ortho_scale = VIEW; co = bpy.data.objects.new("cam", cam); sc.collection.objects.link(co); sc.camera = co
    co.location = (0, -10, 0); co.rotation_euler = (math.pi / 2, 0, 0)

    def mat(name, stops, light=(-.35, -.55, .76), scale=(3, 3, 3), grain=.16, clear=None, back=None):
        m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N = t.nodes.new; L = t.links.new
        g = N("ShaderNodeNewGeometry"); d = N("ShaderNodeVectorMath"); d.operation = "DOT_PRODUCT"; d.inputs[1].default_value = light; L(g.outputs["Normal"], d.inputs[0])
        mp = N("ShaderNodeMapping"); mp.inputs["Scale"].default_value = scale; L(g.outputs["Position"], mp.inputs[0])
        n = N("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = 1.6; n.inputs["Detail"].default_value = 4; L(mp.outputs[0], n.inputs["Vector"])
        a = N("ShaderNodeMath"); a.operation = "MULTIPLY_ADD"; a.inputs[1].default_value = .5; a.inputs[2].default_value = .5 - grain; L(d.outputs["Value"], a.inputs[0])
        b = N("ShaderNodeMath"); b.operation = "MULTIPLY_ADD"; b.inputs[1].default_value = grain * 2; L(n.outputs[0], b.inputs[0]); L(a.outputs[0], b.inputs[2])
        r = N("ShaderNodeValToRGB"); el = r.color_ramp.elements
        while len(el) < len(stops): el.new(.5)
        for e, (p, c) in zip(el, stops): e.position = p; e.color = (*lin(c), 1)
        L(b.outputs[0], r.inputs[0]); em = N("ShaderNodeEmission"); L(r.outputs[0], em.inputs[0]); o = N("ShaderNodeOutputMaterial")
        if back:
            z = N("ShaderNodeSeparateXYZ"); L(g.outputs["Normal"], z.inputs[0]); q = N("ShaderNodeMath"); q.operation = "MULTIPLY_ADD"; q.inputs[1].default_value = .7; L(n.outputs[0], q.inputs[0]); L(z.outputs["Z"], q.inputs[2])
            rb = N("ShaderNodeValToRGB"); rb.color_ramp.elements[0].position = .62; rb.color_ramp.elements[1].position = .92; L(q.outputs[0], rb.inputs[0])
            mm = N("ShaderNodeMix"); mm.data_type = "RGBA"; mm.blend_type = "MULTIPLY"; L(rb.outputs[0], mm.inputs["Factor"]); L(r.outputs[0], mm.inputs[6]); mm.inputs[7].default_value = (*lin(back), 1); L(mm.outputs[2], em.inputs[0])
        if clear is None: L(em.outputs[0], o.inputs[0])
        else:
            m.surface_render_method = "BLENDED"; at = N("ShaderNodeVertexColor"); at.layer_name = "col"; tr = N("ShaderNodeBsdfTransparent"); mx = N("ShaderNodeMixShader")
            L(at.outputs["Alpha"], mx.inputs[0]); L(tr.outputs[0], mx.inputs[1]); L(em.outputs[0], mx.inputs[2]); L(mx.outputs[0], o.inputs[0])
        return m

    skin = mat("skin", ((0, (.07, .13, .20)), (.30, (.14, .25, .33)), (.36, (.28, .42, .48)), (.52, (.46, .60, .61)), (.58, (.68, .79, .74)), (.80, (.84, .90, .80)), (.87, (.98, 1, .92))), light=(-.25, -.86, .44), scale=(2.6, 3, 7), grain=.2, back=(.30, .50, .60))
    fin = mat("fin", ((0, (.12, .34, .42)), (.4, (.20, .46, .54)), (.62, (.52, .80, .78)), (.9, (.88, 1, .94))), scale=(9, 3, 1.2), grain=.3, clear=True)
    bronze = mat("bronze", ((0, (.16, .07, .04)), (.3, (.40, .20, .08)), (.36, (.62, .36, .14)), (.62, (.80, .52, .22)), (.68, (.98, .80, .45)), (1, (1, .95, .75))), scale=(6, 6, 6))
    dark = mat("dark", ((0, (.10, .03, .05)), (1, (.34, .10, .12))))
    eye = mat("eye", ((0, (.02, .03, .05)), (.72, (.04, .07, .10)), (.80, (.95, .75, .35)), (1, (1, .95, .7))), grain=.02)
    tooth = mat("tooth", ((0, (.7, .7, .6)), (1, (1, 1, .95))))
    lamp = mat("lamp", ((0, (1, .62, .20)), (.45, (1, .80, .40)), (.75, (1, .96, .78)), (1, (1, 1, .95))), grain=.03)
    spot = mat("spot", ((0, (.16, .26, .32)), (1, (.36, .48, .52))))

    def obj(name, v, f, m, smooth=True):
        me = bpy.data.meshes.new(name); me.from_pydata([tuple(map(float, p)) for p in v], [], f); o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); me.materials.append(m)
        if smooth: me.shade_smooth()
        return o

    X0, NECK = -3.08, 2.12
    def rad(u):     # half height of the body from tail (0) to the neck (1)
        return .02 + .205 * math.sin(min(1, u / .8) * math.pi / 2) ** .9 - .02 * max(0, (u - .85) / .15)

    def tube(m):
        n, k = 120, 28; v, f = [], []
        for i in range(n + 1):
            u = i / n; x = X0 + (NECK - X0) * u; r = rad(u)
            for j in range(k): a = TAU * j / k; v.append((x, r * .8 * math.cos(a), r * math.sin(a)))
        for i in range(n):
            for j in range(k): q = i * k + j; w = i * k + (j + 1) % k; f.append((q, w, w + k, q + k))
        return obj("body", v, f, m)

    def jaw(upper, open_):
        """Half a snout: a long spoon that hinges at the neck."""
        n, k = 30, 18; v, f = [], []; L = 1.02 if upper else .92
        for i in range(n + 1):
            u = i / n; w = .235 * (1 - u ** 2.6) ** .62 * (1 - .22 * math.sin(math.pi * u)); h = (.255 if upper else .20) * (1 - u ** 3) ** .6 * (1 - (.40 if upper else .2) * u)
            if upper: h += .035 * math.exp(-((u - .30) / .16) ** 2)
            for j in range(k + 1):
                a = math.pi * j / k; v.append((u * L, -w * math.cos(a), (h * math.sin(a) + (0 if 0 < j < k else 0)) * (1 if upper else -1)))
        for i in range(n):
            for j in range(k): q = i * (k + 1) + j; f.append((q, q + 1, q + k + 2, q + k + 1))
        for i in range(n): q = i * (k + 1); f.append((q, q + k + 1, q + 2 * k + 1, q + k))       # the roof of the mouth
        o = obj("jaw", v, f, skin); o.location = (NECK - .16, 0, .0); o.rotation_euler = (0, -open_ * (.55 if upper else 1.0), 0) if upper else (0, open_ * 1.0, 0)
        return o

    def child(o, p): o.parent = p; return o
    def ball(r, at, m, scale=(1, 1, 1)):
        bpy.ops.mesh.primitive_uv_sphere_add(radius=r, location=at, segments=24, ring_count=14); o = bpy.context.object; o.scale = scale; o.data.materials.append(m); bpy.ops.object.shade_smooth(); return o

    os.makedirs(os.path.join(RAW, "render"), exist_ok=True)
    for fr in range(8):
        for o in list(sc.collection.objects):
            if o is not co: bpy.data.objects.remove(o)
        ph = (fr % 6) / 6
        tube(skin)
        # spots along the side
        import random; R = random.Random(4)
        for i in range(26):
            u = .16 + .8 * i / 26 + R.uniform(-.01, .01); r = rad(u); a = R.uniform(.25, 1.0); s = R.uniform(.022, .05)
            ball(s, (X0 + (NECK - X0) * u, -r * .8 * math.cos(a), r * math.sin(a)), spot, (1.7, .35, .8))
        # fins: back and belly, waves that run to the tail
        for side in (1, -1):
            n = 150; v, f, al = [], [], []
            for i in range(n + 1):
                u = i / n * (.96 if side > 0 else .72); x = X0 - .06 + (NECK - X0) * u; r = rad(u)
                tall = (.21 if side > 0 else .15) * math.sin(math.pi * min(1, .12 + u / (.96 if side > 0 else .72) * .92)) ** .5 * (1 + .30 * math.sin(TAU * (u * 9 + ph)) + .12 * math.sin(TAU * (u * 21 + 2 * ph + .3)))
                for k in range(5):
                    q = k / 4; v.append((x - .10 * q, -.02 - .10 * q * math.sin(TAU * (u * 9 + ph + .25)), side * (r * .93 + tall * q))); al.append(.92 - .62 * q ** 1.5)
            for i in range(n):
                for k in range(4): q = i * 5 + k; f.append((q, q + 1, q + 6, q + 5))
            o = obj("fin", v, f, fin); at = o.data.color_attributes.new("col", "FLOAT_COLOR", "POINT")
            for i, a in enumerate(al): at.data[i].color = (1, 1, 1, a)
            o.location.y = .02
        up, lo = jaw(True, JAW[fr]), jaw(False, JAW[fr])
        child(ball(.062, (.36, -.205, .13), eye), up)
        for s in range(5):
            for part, z in ((up, -1), (lo, 1)):
                bpy.ops.mesh.primitive_cone_add(radius1=.026, radius2=0, depth=.13 - .012 * s, location=(.92 - .14 * s, -.13 - .035 * s, z * .055), rotation=(0 if z > 0 else math.pi, 0, 0)); t = bpy.context.object; t.data.materials.append(tooth); child(t, part)
        ball(.15, (NECK + .06, .02, 0), dark, (1, .8, .8))
        # the ring behind the head, and the lamp on its chain under the chin
        bpy.ops.mesh.primitive_torus_add(major_radius=.225, minor_radius=.04, location=(NECK - .16, 0, 0), rotation=(0, math.pi / 2, 0)); bpy.context.object.scale = (1, .85, 1); bpy.context.object.data.materials.append(bronze); bpy.ops.object.shade_smooth()
        lx = NECK - .16 + 1.0 * math.cos(JAW[fr]); lz = -1.0 * math.sin(JAW[fr]) + .03
        ball(.105, (lx, -.05, lz), lamp)
        for a in (0, 1.05, 2.1):
            bpy.ops.mesh.primitive_torus_add(major_radius=.118, minor_radius=.014, location=(lx, -.05, lz), rotation=(math.pi / 2, 0, a) if a == 0 else (math.pi / 2, a, 0)); bpy.context.object.data.materials.append(bronze)
        sc.render.filepath = os.path.join(RAW, "render", "%02d.png" % fr); bpy.ops.render.render(write_still=True)


def pack():
    import numpy as np
    from PIL import Image, ImageFilter
    W, H = CELL; sheet = Image.new("RGBA", (W * COLS, H * ROWS))
    for i in range(8):
        im = Image.open(os.path.join(RAW, "render", "%02d.png" % i)).convert("RGBA"); a = np.asarray(im).astype("f4") / 255
        # a dark painted line round it, so the pale body reads over anything
        fat = np.asarray(im.getchannel("A").filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.GaussianBlur(1.6))).astype("f4") / 255
        al = a[..., 3:]; line = np.clip(fat[..., None] * .85 - al, 0, 1); tot = al + line; rgb = (a[..., :3] * al + np.array([.03, .08, .13]) * line)
        pm = np.dstack([rgb, tot]).reshape(H, 3, W, 3, 4).mean((1, 3)); al2 = pm[..., 3:]; c = np.where(al2 > .003, pm[..., :3] / np.maximum(al2, .003), .1)
        sheet.paste(Image.fromarray((np.clip(np.dstack([c, al2]), 0, 1) * 255 + .5).astype("u1"), "RGBA"), ((i % COLS) * W, (i // COLS) * H))
    sheet.save(OUT, optimize=True)
    bg = Image.new("RGBA", sheet.size, (24, 28, 44, 255)); bg.alpha_composite(sheet); bg.convert("RGB").save(os.path.join(RAW, "check.png")); print(sheet.size, round(sheet.size[0] * sheet.size[1] / 1048576, 2), "MB")


if __name__ == "__main__":
    if "pack" in sys.argv: pack()
    else: render()
