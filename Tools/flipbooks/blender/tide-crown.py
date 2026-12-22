"""flip-tide-crown: the splash Mirel's piece sits in when it reaches the bottom row (Buoy, Presentation/HeroPieceFx.cs).

A ring of water is thrown up and out round a middle that stays empty, so her face shows. Only the front half is drawn: it lies
over the piece like the water round a buoy. The shading and the packing are the wave's (tide-surge.py).

    blender -b --python tide-crown.py -- sim | render        python tide-crown.py pack
"""
import importlib.util, math, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location("surge", os.path.join(HERE, "tide-surge.py")); surge = importlib.util.module_from_spec(spec); spec.loader.exec_module(surge)
RAW = os.path.join(os.path.dirname(surge.RAW), "tide-crown")
OUT = os.path.join(HERE, "..", "..", "..", "Assets", "Heroes", "Resources", "VFX", "flip-tide-crown.png")
VIEW = (3.4, 2.0)
CELL = (184, 108)
FRAMES = list(range(2, 26, 2))   # 12
COLS = 4


def sim(res=150):
    import bpy, numpy as np
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene; sc.render.fps = 30; sc.frame_start = 1; sc.frame_end = 28; sc.gravity = (0, 0, -9.8)

    def box(name, size, at, turn=0):
        bpy.ops.mesh.primitive_cube_add(size=1, location=at, rotation=(0, 0, turn)); o = bpy.context.object; o.name = name; o.scale = size
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True); return o

    dom = box("domain", (3.4, 3.0, 2.4), (0, 0, 1.2)); m = dom.modifiers.new("fluid", "FLUID"); m.fluid_type = "DOMAIN"; d = m.domain_settings
    d.domain_type = "LIQUID"; d.resolution_max = res; d.cache_directory = os.path.join(RAW, "cache"); d.cache_type = "ALL"; d.cache_frame_start = 1; d.cache_frame_end = 28
    d.use_mesh = True; d.mesh_scale = 2; d.mesh_smoothen_pos = 1; d.mesh_smoothen_neg = 1; d.mesh_particle_radius = 1.3; d.particle_randomness = 0.3; d.flip_ratio = 0.98; d.timesteps_max = 6
    d.use_collision_border_front = d.use_collision_border_back = d.use_collision_border_left = d.use_collision_border_right = False
    # the floor drinks what falls on it, so the splash ends in drops and not in a puddle
    drain = box("drain", (3.3, 2.9, 0.2), (0, 0, 0.12)); f = drain.modifiers.new("fluid", "FLUID"); f.fluid_type = "FLOW"; f.flow_settings.flow_type = "LIQUID"; f.flow_settings.flow_behavior = "OUTFLOW"
    rng = np.random.default_rng(5); n = 22
    for i in range(n):
        a = 2 * math.pi * i / n; r = 0.62; o = box("jet%d" % i, (0.09, 0.19, 0.10), (r * math.cos(a), r * math.sin(a), 0.6), a)
        f = o.modifiers.new("fluid", "FLUID"); f.fluid_type = "FLOW"; s = f.flow_settings; s.flow_type = "LIQUID"; s.flow_behavior = "INFLOW"; s.use_initial_velocity = True
        k = 1 + 0.24 * math.sin(a * 7 + 0.7) + 0.10 * (rng.random() - 0.5); side = abs(math.cos(a))
        for fr, up in ((1, 2.4), (4, 3.5)):
            out = 1.0 + 0.5 * side; s.velocity_coord = (out * math.cos(a) + 0.35 * math.sin(a * 3), out * math.sin(a), up * k * (0.72 + 0.28 * side)); s.keyframe_insert("velocity_coord", frame=fr)
        s.use_inflow = True; s.keyframe_insert("use_inflow", frame=1); s.use_inflow = False; s.keyframe_insert("use_inflow", frame=5)
    bpy.context.view_layer.objects.active = dom
    with bpy.context.temp_override(object=dom, active_object=dom, selected_objects=[dom]): bpy.ops.fluid.bake_all()
    for f in range(1, 29):
        sc.frame_set(f); ev = dom.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = ev.to_mesh()
        v = np.zeros(len(me.vertices) * 3, "f4"); me.vertices.foreach_get("co", v); me.calc_loop_triangles(); t = np.zeros(len(me.loop_triangles) * 3, "i4"); me.loop_triangles.foreach_get("vertices", t)
        v = v.reshape(-1, 3) + np.array(dom.location, "f4"); np.savez(os.path.join(RAW, "mesh-%02d.npz" % f), v=v, t=t.reshape(-1, 3)); print("mesh", f, len(v), v.max(0) if len(v) else 0); ev.to_mesh_clear()


def render():
    import bpy, numpy as np
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
    sc.render.engine = "BLENDER_EEVEE"; sc.render.film_transparent = True; sc.view_settings.view_transform = "Standard"; sc.render.image_settings.color_mode = "RGBA"
    sc.render.resolution_x, sc.render.resolution_y = CELL[0] * 2, CELL[1] * 2; sc.eevee.taa_render_samples = 16
    cam = bpy.data.cameras.new("cam"); cam.type = "ORTHO"; cam.ortho_scale = VIEW[0]; co = bpy.data.objects.new("cam", cam); sc.collection.objects.link(co); sc.camera = co
    tilt = math.radians(24); mid = (0, -0.3, 0.62); co.location = (0, mid[1] - 6 * math.cos(tilt), mid[2] + 6 * math.sin(tilt)); co.rotation_euler = (math.pi / 2 - tilt, 0, 0)
    mat = surge.water(); nt = mat.node_tree
    nt.nodes["flow"].inputs["Scale"].default_value = (6, 6, 2); nt.nodes["foamflow"].inputs["Scale"].default_value = (2.2, 2.2, 1.6)
    for f in FRAMES:
        a = np.load(os.path.join(RAW, "mesh-%02d.npz" % f)); v, t = a["v"], a["t"]
        t = t[(v[t][:, :, 1].mean(1) < 0.12)]   # the front half
        me = bpy.data.meshes.new("w"); me.from_pydata(v.tolist(), [], t.tolist()); me.shade_smooth(); me.materials.append(mat)
        # under the crest of its own direction
        ang = np.arctan2(v[:, 1], v[:, 0]); b = np.clip(((ang + math.pi) / (2 * math.pi) * 60).astype(int), 0, 59); top = np.zeros(60); np.maximum.at(top, b, v[:, 2]); top = (np.roll(top, 1) + 2 * top + np.roll(top, -1)) / 4
        at = me.attributes.new("under", "FLOAT", "POINT"); at.data.foreach_set("value", ((top[b] - v[:, 2]) * 2.6).astype("f4"))
        ob = bpy.data.objects.new("w", me); sc.collection.objects.link(ob); sc.render.filepath = os.path.join(RAW, "render", "%02d.png" % f); bpy.ops.render.render(write_still=True)
        bpy.data.objects.remove(ob); bpy.data.meshes.remove(me)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    os.makedirs(RAW, exist_ok=True)
    if args[0] == "sim": sim()
    elif args[0] == "render": render()
    else: surge.lay([surge.clean(os.path.join(RAW, "render", "%02d.png" % f), CELL, 0) for f in FRAMES], COLS, OUT, RAW)
