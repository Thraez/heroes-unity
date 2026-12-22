"""flip-tide-surge: the wave that carries High Tide's bottom row up the board (Mirel, Presentation/Abilities/HighTide.cs).

A real liquid simulation: a long, thin wall of water is shot up from the floor, its crest folds over and throws fingers, then
the push stops and it comes down. The camera climbs with the crest, because the game moves the picture up the board itself.

    blender -b --python tide-surge.py -- sim       bakes the water and saves one mesh a frame (raw folder)
    blender -b --python tide-surge.py -- render    draws the frames from those meshes (straight alpha)
    python tide-surge.py pack                      foam on the crest line, cuts the cells and writes the game sheet
"""
import math, os, sys

RAW = os.path.join(os.path.expanduser("~"), "Documents", "heroes-art-raw", "vfx-3", "tide-surge")
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "..", "Assets", "Heroes", "Resources", "VFX", "flip-tide-surge.png")
WIDE = 5.0                      # five columns of the board; the picture is a little wider
VIEW = (6.0, 2.0)               # what the camera sees, metres
CELL = (432, 144)
FRAMES = list(range(9, 33, 2))  # sim frames kept: 12
COLS, ROWS = 2, 6
FPS = 30


def sim(res=170):
    import bpy, numpy as np
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene; sc.render.fps = FPS; sc.frame_start = 1; sc.frame_end = 34
    sc.use_gravity = True; sc.gravity = (0, 0, -9.8)

    def box(name, size, at):
        bpy.ops.mesh.primitive_cube_add(size=1, location=at); o = bpy.context.object; o.name = name; o.scale = size
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True); return o

    dom = box("domain", (6.8, 2.0, 4.4), (0, 0, 2.2))
    m = dom.modifiers.new("fluid", "FLUID"); m.fluid_type = "DOMAIN"; d = m.domain_settings
    d.domain_type = "LIQUID"; d.resolution_max = res; d.cache_directory = os.path.join(RAW, "cache")
    d.cache_type = "ALL"; d.cache_frame_start = 1; d.cache_frame_end = 34; d.use_mesh = True; d.mesh_scale = 2
    d.mesh_concave_upper = 3.0; d.mesh_concave_lower = 0.3; d.mesh_smoothen_pos = 2; d.mesh_smoothen_neg = 2; d.mesh_particle_radius = 1.6
    d.use_collision_border_front = d.use_collision_border_back = False
    d.use_collision_border_left = d.use_collision_border_right = False
    d.use_flip_particles = True; d.particle_randomness = 0.3; d.flip_ratio = 0.98; d.time_scale = 1.0; d.timesteps_max = 6
    # The wall comes out of blocks side by side. Their speed goes up and down in slow swells over the width, so the crest has a
    # few big shoulders and not a row of spikes, and it grows while the water flows: the late water runs into the early water,
    # piles up under the crest and rolls it over to the front and the sides.
    rng = np.random.default_rng(11); n = 21
    for i in range(n):
        u = (i + 0.5) / n; x = (u - 0.5) * WIDE; edge = min(1, min(u, 1 - u) / 0.2); edge = edge * edge * (3 - 2 * edge)
        o = box("jet%d" % i, (WIDE / n * 1.08, 0.40, 0.26), (x, 0.12 * math.sin(i * 0.8), 0.2))
        f = o.modifiers.new("fluid", "FLUID"); f.fluid_type = "FLOW"; s = f.flow_settings
        s.flow_type = "LIQUID"; s.flow_behavior = "INFLOW"; s.use_initial_velocity = True
        swell = 1 + 0.085 * math.sin(u * 15.5 + 0.8) + 0.06 * math.sin(u * 34 + 2) + 0.04 * (rng.random() - 0.5)
        for fr, up in ((1, 3.4), (6, 5.2), (12, 7.6)):
            s.velocity_coord = (0.9 * math.sin(u * 11), -0.5 - 0.10 * fr + 0.5 * math.sin(i * 1.7), (0.72 + 0.28 * edge) * up * swell); s.keyframe_insert("velocity_coord", frame=fr)
        s.use_inflow = True; s.keyframe_insert("use_inflow", frame=1)
        s.use_inflow = False; s.keyframe_insert("use_inflow", frame=14 + int(3 * rng.random()))
    bpy.context.view_layer.objects.active = dom
    with bpy.context.temp_override(object=dom, active_object=dom, selected_objects=[dom]): bpy.ops.fluid.bake_all()
    for f in range(1, 35):
        sc.frame_set(f); ev = dom.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = ev.to_mesh()
        v = np.zeros(len(me.vertices) * 3, "f4"); me.vertices.foreach_get("co", v)
        me.calc_loop_triangles(); t = np.zeros(len(me.loop_triangles) * 3, "i4"); me.loop_triangles.foreach_get("vertices", t)
        v = v.reshape(-1, 3) + np.array(dom.location, "f4"); np.savez(os.path.join(RAW, "mesh-%02d.npz" % f), v=v, t=t.reshape(-1, 3))
        print("mesh", f, len(v), v.min(0) if len(v) else 0, v.max(0) if len(v) else 0); ev.to_mesh_clear()


def crest(v):
    """The height the crest stands at: the middle of the highest points over the width, so one stray drop does not lift the camera."""
    import numpy as np
    tops = []
    for x in np.linspace(-2.0, 2.0, 21):
        z = v[abs(v[:, 0] - x) < 0.12, 2]
        if len(z): tops.append(np.percentile(z, 97))
    return float(np.median(tops)) if tops else 0.3


def water():
    import bpy
    m = bpy.data.materials.new("water"); m.use_nodes = True; nt = m.node_tree; N = nt.nodes; L = nt.links; N.clear()
    def node(kind, **k):
        n = N.new(kind)
        for a, b in k.items(): setattr(n, a, b)
        return n
    geo = node("ShaderNodeNewGeometry"); pass
    # streaks that run up with the water: noise pulled long in z, carried by an offset set every frame
    comb = node("ShaderNodeMapping"); comb.name = "flow"; comb.inputs["Scale"].default_value = (3.2, 3.2, 0.85); L.new(geo.outputs["Position"], comb.inputs[0])
    streak = node("ShaderNodeTexNoise"); streak.inputs["Scale"].default_value = 1.6; streak.inputs["Detail"].default_value = 3; streak.inputs["Distortion"].default_value = 1.1; L.new(comb.outputs[0], streak.inputs[0])
    bump = node("ShaderNodeBump"); bump.inputs["Strength"].default_value = 0.22; bump.inputs["Distance"].default_value = 0.16; L.new(streak.outputs[0], bump.inputs["Height"])
    light = node("ShaderNodeVectorMath", operation="DOT_PRODUCT"); light.inputs[1].default_value = (-0.42, -0.42, 0.80); L.new(bump.outputs[0], light.inputs[0])
    ramp = node("ShaderNodeValToRGB"); cr = ramp.color_ramp; cr.interpolation = "LINEAR"
    cr.elements[0].position = 0.0; cr.elements[0].color = (0.004, 0.045, 0.27, 1); cr.elements[1].position = 1.0; cr.elements[1].color = (0.80, 0.97, 1, 1)
    for p, c in ((0.22, (0.008, 0.09, 0.45, 1)), (0.27, (0.012, 0.16, 0.68, 1)), (0.50, (0.015, 0.25, 0.86, 1)), (0.55, (0.04, 0.42, 0.95, 1)), (0.74, (0.10, 0.58, 1, 1)), (0.80, (0.42, 0.85, 1, 1))):
        e = cr.elements.new(p); e.color = c
    half = node("ShaderNodeMath", operation="MULTIPLY_ADD"); half.inputs[1].default_value = 0.72; half.inputs[2].default_value = 0.20; L.new(light.outputs["Value"], half.inputs[0]); L.new(half.outputs[0], ramp.inputs[0])
    # foam: under the crest line, broken up by noise into lace
    under = node("ShaderNodeAttribute"); under.attribute_name = "under"   # metres under the crest of its own column
    high = node("ShaderNodeMapRange"); high.inputs["From Min"].default_value = 0.75; high.inputs["From Max"].default_value = 0.0; L.new(under.outputs["Fac"], high.inputs[0])
    foam = node("ShaderNodeTexNoise"); foam.inputs["Scale"].default_value = 5.5; foam.inputs["Detail"].default_value = 5; foam.inputs["Roughness"].default_value = 0.62
    fm = node("ShaderNodeMapping"); fm.name = "foamflow"; fm.inputs["Scale"].default_value = (1, 1, 0.7); L.new(geo.outputs["Position"], fm.inputs[0]); L.new(fm.outputs[0], foam.inputs[0])
    add = node("ShaderNodeMath", operation="MULTIPLY_ADD"); add.inputs[1].default_value = 0.62; L.new(high.outputs[0], add.inputs[0]); L.new(foam.outputs[0], add.inputs[2])
    fr = node("ShaderNodeValToRGB"); fr.color_ramp.elements[0].position = 0.80; fr.color_ramp.elements[1].position = 0.86; L.new(add.outputs[0], fr.inputs[0])
    white = node("ShaderNodeValToRGB"); w = white.color_ramp; w.elements[0].color = (0.22, 0.60, 0.92, 1); w.elements[1].color = (1, 1, 1, 1); w.elements[0].position = 0.15; w.elements[1].position = 0.45; L.new(half.outputs[0], white.inputs[0])
    mix = node("ShaderNodeMix", data_type="RGBA"); L.new(fr.outputs[0], mix.inputs["Factor"]); L.new(ramp.outputs[0], mix.inputs[6]); L.new(white.outputs[0], mix.inputs[7])
    em = node("ShaderNodeEmission"); L.new(mix.outputs[2], em.inputs[0]); out = node("ShaderNodeOutputMaterial"); L.new(em.outputs[0], out.inputs[0])
    return m


def render(frames):
    import bpy, numpy as np
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
    sc.render.engine = "BLENDER_EEVEE"; sc.render.film_transparent = True; sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x, sc.render.resolution_y = CELL[0] * 2, CELL[1] * 2; sc.render.image_settings.color_mode = "RGBA"
    try: sc.eevee.taa_render_samples = 16
    except Exception: pass
    cam = bpy.data.cameras.new("cam"); cam.type = "ORTHO"; cam.ortho_scale = VIEW[0]; co = bpy.data.objects.new("cam", cam); sc.collection.objects.link(co); sc.camera = co
    mat = water(); nt = mat.node_tree
    lift = 0; last = None
    for f in range(1, 35):
        a = np.load(os.path.join(RAW, "mesh-%02d.npz" % f)); v, t = a["v"], a["t"]
        if len(v) == 0: continue
        z = crest(v); last = z if last is None else last + (z - last) * 0.6   # the camera climbs smoothly
        if f not in frames: continue
        me = bpy.data.meshes.new("w%d" % f); me.from_pydata(v.tolist(), [], t.tolist()); me.shade_smooth(); me.materials.append(mat)
        ob = bpy.data.objects.new("w%d" % f, me); sc.collection.objects.link(ob)
        bins = np.clip(((v[:, 0] + 3.6) / 0.09).astype(int), 0, 79); top = np.full(80, -1.0); np.maximum.at(top, bins, v[:, 2]); k = np.exp(-np.linspace(-1.6, 1.6, 7) ** 2); k /= k.sum()
        top = np.where(top < 0, 0, top); top = np.convolve(np.pad(top, 3, "edge"), k, "valid"); at = me.attributes.new("under", "FLOAT", "POINT"); at.data.foreach_set("value", (top[bins] - v[:, 2]).astype("f4"))
        nt.nodes["flow"].inputs["Location"].default_value = (0, 0, -0.85 * last * 0.9); nt.nodes["foamflow"].inputs["Location"].default_value = (0, 0, -0.7 * last * 0.9)
        co.location = (0, -6, last - VIEW[1] * 0.14); co.rotation_euler = (math.pi / 2, 0, 0)
        sc.render.filepath = os.path.join(RAW, "render", "%02d.png" % f); bpy.ops.render.render(write_still=True); print("crest", f, round(z, 2), round(last, 2))
        bpy.data.objects.remove(ob); bpy.data.meshes.remove(me)


def clean(path, cell, foot=0.62):
    """One rendered frame as a cell: a bright line where the water ends against the air, as the painted water has, and a foot
    that melts away, so the picture can stand on nothing."""
    import numpy as np
    from PIL import Image, ImageFilter
    W, H = cell; im = Image.open(path).convert("RGBA"); a = np.asarray(im).astype("f4") / 255
    al = a[..., 3]; soft = np.asarray(im.getchannel("A").filter(ImageFilter.GaussianBlur(3.0))).astype("f4") / 255
    rim = np.clip((0.93 - soft) / 0.35, 0, 1) * al; rgb = a[..., :3] * (1 - rim[..., None] * 0.75) + np.array([0.86, 0.97, 1.0]) * rim[..., None] * 0.75
    rows = np.where((al > 0.5).mean(1) > 0.25)[0]
    if foot > 0 and len(rows):
        low = min(1.0, (rows[-1] + 1) / im.height); top = rows[0] / im.height; start = max(top + 0.35 * (low - top), min(foot, low - 0.12))
        k = 1 - np.clip((np.linspace(0, 1, im.height)[:, None] - start) / (low - start), 0, 1); al = al * k * k * (3 - 2 * k)
    x = np.linspace(0, 1, im.width)[None, :]; al = al * np.clip(np.minimum(x, 1 - x) / 0.03, 0, 1)
    pm = np.dstack([rgb * al[..., None], al]); q = pm.reshape(H, 2, W, 2, 4).mean((1, 3)); al2 = q[..., 3:]; c = np.where(al2 > 0.003, q[..., :3] / np.maximum(al2, 0.003), 0.6)
    return Image.fromarray((np.clip(np.dstack([c, al2]), 0, 1) * 255 + 0.5).astype("u1"), "RGBA")


def lay(cells, cols, out, raw):
    from PIL import Image
    W, H = cells[0].size; rows = -(-len(cells) // cols); sheet = Image.new("RGBA", (W * cols, H * rows))
    for i, c in enumerate(cells): sheet.paste(c, ((i % cols) * W, (i // cols) * H))
    sheet.save(out, optimize=True)
    bg = Image.new("RGBA", sheet.size, (52, 44, 66, 255)); bg.alpha_composite(sheet); bg.convert("RGB").save(os.path.join(raw, "check.png")); print(sheet.size, round(sheet.size[0] * sheet.size[1] / 1048576, 2), "MB")


def pack():
    lay([clean(os.path.join(RAW, "render", "%02d.png" % f), CELL) for f in FRAMES], COLS, OUT, RAW)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    if args[0] == "sim": sim(int(args[1]) if len(args) > 1 else 170)
    elif args[0] == "render": render(FRAMES if len(args) < 2 else [int(x) for x in args[1].split(",")])
    else: pack()
