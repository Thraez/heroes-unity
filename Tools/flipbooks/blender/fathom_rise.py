"""flip-fathom-rise: the deep that comes up under the boss (Halda, Presentation/Abilities/FathomDrop.cs).

A real liquid simulation: a ring of jets under the floor throws up a column of black water. It bulges, its crown opens and it
falls back into itself. Lamp light burns low inside it, so its foot is bronze; the body is deep teal, and every tongue of it
ends in pale foam, so it stands out on a dark boss.

    blender -b --python fathom_rise.py -- sim       bakes the water and saves one mesh a frame (raw folder)
    blender -b --python fathom_rise.py -- render    draws the frames from those meshes (straight alpha)
    python fathom_rise.py pack [out.png]            cuts the cells and writes the game sheet (or a trial one)
"""
import math, os, sys

RAW = os.path.join(os.path.expanduser("~"), "Documents", "heroes-art-raw", "vfx-3", "fathom-rise")
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "Assets", "Heroes", "Resources", "VFX", "flip-fathom-rise.png")
CELL = (232, 336); VIEW = 4.35      # metres from the floor to the top of the picture
LAST = 40
FRAMES = [7, 10, 13, 15, 17, 19, 21, 23, 25, 28, 32, 37]; COLS = 4


def sim(res=150):
    import bpy, numpy as np
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene; sc.render.fps = 30; sc.frame_start = 1; sc.frame_end = LAST; sc.use_gravity = True; sc.gravity = (0, 0, -9.8)

    def box(name, size, at):
        bpy.ops.mesh.primitive_cube_add(size=1, location=at); o = bpy.context.object; o.name = name; o.scale = size
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True); return o

    dom = box("domain", (3.4, 2.6, 5.0), (0, 0, 2.5))
    m = dom.modifiers.new("fluid", "FLUID"); m.fluid_type = "DOMAIN"; d = m.domain_settings
    d.domain_type = "LIQUID"; d.resolution_max = res; d.cache_directory = os.path.join(RAW, "cache")
    d.cache_type = "ALL"; d.cache_frame_start = 1; d.cache_frame_end = LAST; d.use_mesh = True; d.mesh_scale = 2
    d.mesh_concave_upper = 3.0; d.mesh_concave_lower = 0.3; d.mesh_smoothen_pos = 2; d.mesh_smoothen_neg = 2; d.mesh_particle_radius = 1.6
    d.use_collision_border_front = d.use_collision_border_back = d.use_collision_border_left = d.use_collision_border_right = False
    d.use_flip_particles = True; d.particle_randomness = 0.35; d.flip_ratio = 0.98; d.time_scale = 1.25; d.timesteps_max = 10
    rng = np.random.default_rng(5)
    # two rings: the inner one shoots high, the outer one opens to the sides and stays low; both turn a little, so the column twists
    for ring, (n, r, up, out, size) in enumerate(((5, 0.20, 15.0, 0.3, 0.32), (11, 0.52, 10.0, 1.1, 0.28))):
        for i in range(n):
            a = 2 * math.pi * i / n + ring * 0.4; x, y = r * math.cos(a), r * math.sin(a) * 0.8
            o = box("jet%d-%d" % (ring, i), (size, size, 0.26), (x, y, 0.2))
            f = o.modifiers.new("fluid", "FLUID"); f.fluid_type = "FLOW"; s = f.flow_settings
            s.flow_type = "LIQUID"; s.flow_behavior = "INFLOW"; s.use_initial_velocity = True
            k = 1 + 0.16 * (rng.random() - 0.5) + 0.1 * math.sin(3 * a)
            for fr, q in ((1, 0.55), (5, 0.9), (10, 1.0), (15, 0.6)):
                s.velocity_coord = (out * math.cos(a) - 1.3 * math.sin(a), out * math.sin(a) + 1.3 * math.cos(a), up * q * k); s.keyframe_insert("velocity_coord", frame=fr)
            s.use_inflow = True; s.keyframe_insert("use_inflow", frame=1)
            s.use_inflow = False; s.keyframe_insert("use_inflow", frame=(15 if ring == 0 else 18) + int(3 * rng.random()))
    bpy.context.view_layer.objects.active = dom
    with bpy.context.temp_override(object=dom, active_object=dom, selected_objects=[dom]): bpy.ops.fluid.bake_all()
    for f in range(1, LAST + 1):
        sc.frame_set(f); ev = dom.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = ev.to_mesh()
        v = np.zeros(len(me.vertices) * 3, "f4"); me.vertices.foreach_get("co", v)
        me.calc_loop_triangles(); t = np.zeros(len(me.loop_triangles) * 3, "i4"); me.loop_triangles.foreach_get("vertices", t)
        v = v.reshape(-1, 3) + np.array(dom.location, "f4"); np.savez(os.path.join(RAW, "mesh-%02d.npz" % f), v=v, t=t.reshape(-1, 3))
        print("mesh", f, len(v), v.min(0) if len(v) else 0, v.max(0) if len(v) else 0); ev.to_mesh_clear()


def water():
    import bpy
    m = bpy.data.materials.new("deep"); m.use_nodes = True; nt = m.node_tree; N = nt.nodes; L = nt.links.new; N.clear()
    def node(kind, **k):
        n = N.new(kind)
        for a, b in k.items(): setattr(n, a, b)
        return n
    def ramp(stops):
        r = node("ShaderNodeValToRGB"); el = r.color_ramp.elements
        while len(el) < len(stops): el.new(0.5)
        for e, (p, c) in zip(el, stops): e.position = p; e.color = (*c, 1)
        return r
    geo = node("ShaderNodeNewGeometry")
    flow = node("ShaderNodeMapping"); flow.name = "flow"; flow.inputs["Scale"].default_value = (3.4, 3.4, 0.8); L(geo.outputs["Position"], flow.inputs[0])
    streak = node("ShaderNodeTexNoise"); streak.inputs["Scale"].default_value = 1.7; streak.inputs["Detail"].default_value = 3; streak.inputs["Distortion"].default_value = 1.2; L(flow.outputs[0], streak.inputs[0])
    bump = node("ShaderNodeBump"); bump.inputs["Strength"].default_value = 0.3; bump.inputs["Distance"].default_value = 0.18; L(streak.outputs[0], bump.inputs["Height"])
    # cold light from the upper left, in painted steps: black water, deep teal, a thin pale edge
    cold = node("ShaderNodeVectorMath", operation="DOT_PRODUCT"); cold.inputs[1].default_value = (-0.62, -0.38, 0.68); L(bump.outputs[0], cold.inputs[0])
    ch = node("ShaderNodeMath", operation="MULTIPLY_ADD"); ch.inputs[1].default_value = 0.7; ch.inputs[2].default_value = 0.22; L(cold.outputs["Value"], ch.inputs[0])
    cr = ramp(((0, (0.002, 0.010, 0.030)), (0.30, (0.003, 0.024, 0.060)), (0.38, (0.005, 0.060, 0.125)), (0.56, (0.010, 0.125, 0.22)), (0.63, (0.020, 0.26, 0.37)), (0.78, (0.055, 0.45, 0.55)), (0.84, (0.42, 0.82, 0.84)), (1, (0.85, 1.0, 0.97)))); L(ch.outputs[0], cr.inputs[0])
    # the lamp underneath: bronze on what faces down and on the thin places near the foot
    warm = node("ShaderNodeVectorMath", operation="DOT_PRODUCT"); warm.inputs[1].default_value = (0.35, -0.5, -0.79); L(bump.outputs[0], warm.inputs[0])
    sep = node("ShaderNodeSeparateXYZ"); L(geo.outputs["Position"], sep.inputs[0])
    low = node("ShaderNodeMapRange"); low.inputs["From Min"].default_value = 2.3; low.inputs["From Max"].default_value = 0.2; L(sep.outputs["Z"], low.inputs[0])
    wh = node("ShaderNodeMath", operation="MULTIPLY_ADD"); wh.name = "lamp"; wh.inputs[1].default_value = 0.5; wh.inputs[2].default_value = 0.37; L(warm.outputs["Value"], wh.inputs[0])
    wl = node("ShaderNodeMath", operation="MULTIPLY"); L(wh.outputs[0], wl.inputs[0]); L(low.outputs[0], wl.inputs[1])
    wr = ramp(((0.30, (0, 0, 0)), (0.42, (0.035, 0.012, 0.002)), (0.50, (0.16, 0.055, 0.008)), (0.56, (0.42, 0.16, 0.025)), (0.68, (0.90, 0.40, 0.08)), (0.80, (1, 0.72, 0.30)))); L(wl.outputs[0], wr.inputs[0])
    add = node("ShaderNodeMix", data_type="RGBA", blend_type="ADD"); add.inputs["Factor"].default_value = 1; L(cr.outputs[0], add.inputs[6]); L(wr.outputs[0], add.inputs[7])
    # foam: every vertex knows how near it is to the top of its tongue of water; the noise tears its edge
    at = node("ShaderNodeAttribute"); at.attribute_name = "foam"; fm = node("ShaderNodeMath", operation="MULTIPLY_ADD"); fm.inputs[1].default_value = 0.9; L(streak.outputs[0], fm.inputs[0]); L(at.outputs["Fac"], fm.inputs[2])
    fr = ramp(((0.70, (0, 0, 0)), (0.76, (0.5, 0.5, 0.5)), (0.83, (0.6, 0.6, 0.6)), (0.88, (1, 1, 1)))); half = node("ShaderNodeMath", operation="MULTIPLY"); half.inputs[1].default_value = 1 / 1.2; L(fm.outputs[0], half.inputs[0]); L(half.outputs[0], fr.inputs[0])
    lit = node("ShaderNodeMapRange"); lit.inputs["From Min"].default_value = 0.2; lit.inputs["From Max"].default_value = 0.8; L(ch.outputs[0], lit.inputs[0])
    white = node("ShaderNodeMix", data_type="RGBA"); white.inputs[6].default_value = (0.30, 0.66, 0.74, 1); white.inputs[7].default_value = (0.90, 1.0, 0.98, 1); L(lit.outputs[0], white.inputs["Factor"])
    foam = node("ShaderNodeMix", data_type="RGBA"); L(fr.outputs[0], foam.inputs["Factor"]); L(add.outputs[2], foam.inputs[6]); L(white.outputs[2], foam.inputs[7])
    em = node("ShaderNodeEmission"); L(foam.outputs[2], em.inputs[0]); out = node("ShaderNodeOutputMaterial"); L(em.outputs[0], out.inputs[0])
    return m


def foam_of(v, deep=0.75):
    """0 to 1 a vertex: 1 at the top of the water over that place, 0 from `deep` metres under it."""
    import numpy as np
    n = 40; x0, x1 = v[:, 0].min(), v[:, 0].max() + 1e-4; b = ((v[:, 0] - x0) / (x1 - x0) * n).astype(int); top = np.full(n, -1.0); np.maximum.at(top, b, v[:, 2])
    pad = np.pad(top, 1, mode="edge"); top = (pad[:-2] + 2 * pad[1:-1] + pad[2:]) / 4
    return np.clip(1 - (np.interp((v[:, 0] - x0) / (x1 - x0) * n - 0.5, np.arange(n), top) - v[:, 2]) / deep, 0, 1)


def render(frames):
    import bpy, numpy as np
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
    sc.render.engine = "BLENDER_EEVEE"; sc.render.film_transparent = True; sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x, sc.render.resolution_y = CELL[0] * 3, CELL[1] * 3; sc.render.image_settings.color_mode = "RGBA"
    try: sc.eevee.taa_render_samples = 16
    except Exception: pass
    cam = bpy.data.cameras.new("cam"); cam.type = "ORTHO"; cam.ortho_scale = VIEW; co = bpy.data.objects.new("cam", cam); sc.collection.objects.link(co); sc.camera = co
    co.location = (0, -8, VIEW / 2 - 0.12); co.rotation_euler = (math.pi / 2, 0, 0)
    mat = water()
    for f in frames:
        a = np.load(os.path.join(RAW, "mesh-%02d.npz" % f)); v, t = a["v"], a["t"]
        me = bpy.data.meshes.new("w%d" % f); me.from_pydata(v.tolist(), [], t.tolist()); me.shade_smooth(); me.materials.append(mat)
        me.attributes.new("foam", "FLOAT", "POINT").data.foreach_set("value", foam_of(v).astype("f4"))
        ob = bpy.data.objects.new("w%d" % f, me); sc.collection.objects.link(ob)
        mat.node_tree.nodes["flow"].inputs["Location"].default_value = (0, 0, -0.10 * f)
        sc.render.filepath = os.path.join(RAW, "render", "%02d.png" % f); bpy.ops.render.render(write_still=True)
        bpy.data.objects.remove(ob); bpy.data.meshes.remove(me)


def pack(out=OUT):
    import numpy as np
    from PIL import Image, ImageFilter
    W, H = CELL; rows = -(-len(FRAMES) // COLS); sheet = Image.new("RGBA", (W * COLS, H * rows))
    for i, f in enumerate(FRAMES):
        im = Image.open(os.path.join(RAW, "render", "%02d.png" % f)).convert("RGBA"); a = np.asarray(im).astype("f4") / 255; al = a[..., 3]
        soft = np.asarray(im.getchannel("A").filter(ImageFilter.GaussianBlur(3.5))).astype("f4") / 255
        rim = np.clip((0.9 - soft) / 0.4, 0, 1) * al; rgb = a[..., :3] * (1 - rim[..., None] * 0.6) + np.array([0.42, 0.78, 0.78]) * rim[..., None] * 0.6
        # it stands on nothing: the foot melts away, and it thins out at the end
        y = np.linspace(0, 1, im.height)[:, None]; k = 1 - np.clip((y - 0.86) / 0.13, 0, 1); al = al * k * k * (3 - 2 * k)
        x = np.linspace(0, 1, im.width)[None, :]; x = np.abs(x * 2 - 1); al = al * np.clip((1 - x ** 2.2 - 0.45 * np.clip(0.35 - y, 0, 1)) / 0.22, 0, 1) * np.clip(y / 0.09, 0, 1) * (1, 1, 1, 1, 1, 1, 1, .95, .85, .66, .42, .18)[i]
        pm = np.dstack([rgb * al[..., None], al]).reshape(H, 3, W, 3, 4).mean((1, 3)); al2 = pm[..., 3:]; c = np.where(al2 > 0.003, pm[..., :3] / np.maximum(al2, 0.003), 0.1)
        sheet.paste(Image.fromarray((np.clip(np.dstack([c, al2]), 0, 1) * 255 + 0.5).astype("u1"), "RGBA"), ((i % COLS) * W, (i // COLS) * H))
    sheet.save(out, optimize=True)
    bg = Image.new("RGBA", sheet.size, (52, 44, 66, 255)); bg.alpha_composite(sheet); bg.convert("RGB").save(os.path.join(RAW, "check.png")); print(sheet.size, round(sheet.size[0] * sheet.size[1] / 1048576, 2), "MB")


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    if args[0] == "sim": sim(int(args[1]) if len(args) > 1 else 150)
    elif args[0] == "render": render(FRAMES)
    else: pack(*args[1:2])
