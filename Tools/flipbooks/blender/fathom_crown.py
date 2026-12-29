"""flip-fathom-crown: the splash out of the hole when the floor drops into the deep (Halda, Presentation/Abilities/FathomPit.cs).

The same liquid simulation and the same water as fathom_rise.py. A long oval ring of jets throws a low crown up along the
edge of the hole, a second later one in the middle throws a short spout. Seen a little from above, as the board is.

    blender -b --python fathom_crown.py -- sim       bakes the water and saves one mesh a frame (raw folder)
    blender -b --python fathom_crown.py -- render    draws the frames from those meshes (straight alpha)
    python fathom_crown.py pack [out.png]            cuts the cells and writes the game sheet (or a trial one)
"""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fathom_rise as rise

RAW = os.path.join(os.path.expanduser("~"), "Documents", "heroes-art-raw", "vfx-3", "fathom-crown")
OUT = os.path.join(os.path.dirname(rise.OUT), "flip-fathom-crown.png")
CELL = (384, 208); WIDE = 7.0      # metres across the picture
LAST = 28
FRAMES = [2, 4, 5, 6, 7, 9, 11, 13, 14, 16, 18, 20]; COLS = 4
FADE = (1, 1, 1, 1, 1, 1, 1, .92, .78, .56, .34, .14)


def sim(res=170):
    import bpy, numpy as np
    os.makedirs(RAW, exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene; sc.render.fps = 30; sc.frame_start = 1; sc.frame_end = LAST; sc.use_gravity = True; sc.gravity = (0, 0, -9.8)

    def box(name, size, at):
        bpy.ops.mesh.primitive_cube_add(size=1, location=at); o = bpy.context.object; o.name = name; o.scale = size
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True); return o

    dom = box("domain", (6.8, 3.4, 3.6), (0, 0, 1.8))
    m = dom.modifiers.new("fluid", "FLUID"); m.fluid_type = "DOMAIN"; d = m.domain_settings
    d.domain_type = "LIQUID"; d.resolution_max = res; d.cache_directory = os.path.join(RAW, "cache")
    d.cache_type = "ALL"; d.cache_frame_start = 1; d.cache_frame_end = LAST; d.use_mesh = True; d.mesh_scale = 2
    d.mesh_concave_upper = 3.0; d.mesh_concave_lower = 0.3; d.mesh_smoothen_pos = 2; d.mesh_smoothen_neg = 2; d.mesh_particle_radius = 1.6
    d.use_collision_border_front = d.use_collision_border_back = d.use_collision_border_left = d.use_collision_border_right = d.use_collision_border_bottom = False      # what falls back runs out, so no pool builds up
    d.use_flip_particles = True; d.particle_randomness = 0.4; d.flip_ratio = 0.98; d.time_scale = 1.25; d.timesteps_max = 10
    rng = np.random.default_rng(11)

    def jet(name, x, y, size, way, first, last):
        o = box(name, (size, size, 0.2), (x, y, 0.14)); f = o.modifiers.new("fluid", "FLUID"); f.fluid_type = "FLOW"; s = f.flow_settings
        s.flow_type = "LIQUID"; s.flow_behavior = "INFLOW"; s.use_initial_velocity = True; s.velocity_coord = way
        if first > 1: s.use_inflow = False; s.keyframe_insert("use_inflow", frame=1)
        s.use_inflow = True; s.keyframe_insert("use_inflow", frame=first); s.use_inflow = False; s.keyframe_insert("use_inflow", frame=last)

    n = 30
    for i in range(n):
        # the jets overlap, so the crown is one sheet of water; its rim goes up and down in a few slow waves
        a = 2 * math.pi * i / n; up = 6.9 * (1 + 0.13 * math.sin(3 * a + 1) + 0.10 * math.sin(7 * a) + 0.08 * (rng.random() - 0.5))
        jet("ring%d" % i, 1.75 * math.cos(a), 0.7 * math.sin(a), 0.44, (2.2 * math.cos(a), 1.0 * math.sin(a), up), 1, 6)
    for i in range(5):
        a = 2 * math.pi * i / 5; jet("spout%d" % i, 0.2 * math.cos(a), 0.2 * math.sin(a), 0.34, (0.7 * math.cos(a), 0.5 * math.sin(a), 7.0 + 1.6 * rng.random()), 4, 9)
    bpy.context.view_layer.objects.active = dom
    with bpy.context.temp_override(object=dom, active_object=dom, selected_objects=[dom]): bpy.ops.fluid.bake_all()
    for f in range(1, LAST + 1):
        sc.frame_set(f); ev = dom.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = ev.to_mesh()
        v = np.zeros(len(me.vertices) * 3, "f4"); me.vertices.foreach_get("co", v)
        me.calc_loop_triangles(); t = np.zeros(len(me.loop_triangles) * 3, "i4"); me.loop_triangles.foreach_get("vertices", t)
        v = v.reshape(-1, 3) + np.array(dom.location, "f4"); np.savez(os.path.join(RAW, "mesh-%02d.npz" % f), v=v, t=t.reshape(-1, 3))
        print("mesh", f, len(v), v.max(0) if len(v) else 0); ev.to_mesh_clear()


def render():
    import bpy, numpy as np
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
    sc.render.engine = "BLENDER_EEVEE"; sc.render.film_transparent = True; sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x, sc.render.resolution_y = CELL[0] * 3, CELL[1] * 3; sc.render.image_settings.color_mode = "RGBA"
    try: sc.eevee.taa_render_samples = 16
    except Exception: pass
    tilt = math.radians(24); cam = bpy.data.cameras.new("cam"); cam.type = "ORTHO"; cam.ortho_scale = WIDE; co = bpy.data.objects.new("cam", cam); sc.collection.objects.link(co); sc.camera = co
    co.location = (0, -10 * math.cos(tilt), 1.15 + 10 * math.sin(tilt)); co.rotation_euler = (math.pi / 2 - tilt, 0, 0)
    mat = rise.water(); mat.node_tree.nodes["lamp"].inputs[2].default_value = 0.16      # only a little of the lamp gets up here
    for f in FRAMES:
        a = np.load(os.path.join(RAW, "mesh-%02d.npz" % f)); v, t = a["v"], a["t"]
        if len(v) == 0: continue
        me = bpy.data.meshes.new("w%d" % f); me.from_pydata(v.tolist(), [], t.tolist()); me.shade_smooth(); me.materials.append(mat)
        me.attributes.new("foam", "FLOAT", "POINT").data.foreach_set("value", (rise.foam_of(v, 0.6) * np.clip((v[:, 2] - 0.4) / 0.6, 0, 1)).astype("f4"))
        ob = bpy.data.objects.new("w%d" % f, me); sc.collection.objects.link(ob)
        mat.node_tree.nodes["flow"].inputs["Location"].default_value = (0, 0, -0.10 * f)
        sc.render.filepath = os.path.join(RAW, "render", "%02d.png" % f); bpy.ops.render.render(write_still=True)
        bpy.data.objects.remove(ob); bpy.data.meshes.remove(me)


def pack(out=OUT):
    import numpy as np
    from PIL import Image, ImageFilter
    W, H = CELL; sheet = Image.new("RGBA", (W * COLS, H * -(-len(FRAMES) // COLS)))
    for i, f in enumerate(FRAMES):
        im = Image.open(os.path.join(RAW, "render", "%02d.png" % f)).convert("RGBA"); a = np.asarray(im).astype("f4") / 255; al = a[..., 3]
        soft = np.asarray(im.getchannel("A").filter(ImageFilter.GaussianBlur(3.5))).astype("f4") / 255
        rim = np.clip((0.9 - soft) / 0.4, 0, 1) * al; rgb = a[..., :3] * (1 - rim[..., None] * 0.5) + np.array([0.5, 0.85, 0.86]) * rim[..., None] * 0.5
        # the foot melts into the black water, and nothing ends in a cut at the sides
        y = np.linspace(0, 1, im.height)[:, None]; k = 1 - np.clip((y - 0.62 - 0.12 * (1 - i / 11)) / 0.24, 0, 1); x = np.abs(np.linspace(-1, 1, im.width))[None, :]
        al = al * k * k * (3 - 2 * k) * np.clip((1 - x) / 0.06, 0, 1) * np.clip(y / 0.06, 0, 1) * FADE[i]
        pm = np.dstack([rgb * al[..., None], al]).reshape(H, 3, W, 3, 4).mean((1, 3)); al2 = pm[..., 3:]; c = np.where(al2 > 0.003, pm[..., :3] / np.maximum(al2, 0.003), 0.1)
        sheet.paste(Image.fromarray((np.clip(np.dstack([c, al2]), 0, 1) * 255 + 0.5).astype("u1"), "RGBA"), ((i % COLS) * W, (i // COLS) * H))
    sheet.save(out, optimize=True)
    bg = Image.new("RGBA", sheet.size, (30, 34, 50, 255)); bg.alpha_composite(sheet); bg.convert("RGB").save(os.path.join(RAW, "check.png")); print(sheet.size, round(sheet.size[0] * sheet.size[1] / 1048576, 2), "MB")


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    if args[0] == "sim": sim(int(args[1]) if len(args) > 1 else 170)
    elif args[0] == "render": render()
    else: pack(*args[1:2])
