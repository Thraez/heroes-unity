"""Tamsin's charge going off: a real gas simulation (Mantaflow). Black powder bursts out of one point on all sides, its fire
rolls over inside it and goes out, and the dark smoke tears open. A cut-out (straight alpha), so the smoke is dark on the boss.

    blender -b --python powder.py -- [raw folder] [out folder]     bakes, renders and packs flip-powder.png (5 x 2 cells of 230)
"""
import bpy, math, os, random, shutil, sys
import numpy as np

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
HERE = os.path.dirname(os.path.abspath(__file__))
RAW = args[0] if args else os.path.join(os.path.expanduser("~"), "Documents", "heroes-art-raw", "vfx-3", "powder")
OUT = os.path.abspath(args[1] if len(args) > 1 else os.path.join(HERE, "..", "..", "..", "Assets", "Heroes", "Resources", "VFX"))
W, SS, COLS, ROWS = 232, 2, 5, 2
TAKE = [int(x) for x in os.environ.get("TAKE", "3,4,5,6,8,10,12,14,17,20").split(",")]
RES, LAST = int(os.environ.get("RES", 128)), max(TAKE)
CACHE = os.path.join(RAW, "cache"); os.makedirs(RAW, exist_ok=True); shutil.rmtree(CACHE, ignore_errors=True); os.makedirs(CACHE)
random.seed(4)

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene; sc.frame_start, sc.frame_end = 1, LAST; sc.render.fps = 30
sc.render.engine = "BLENDER_EEVEE"; sc.eevee.taa_render_samples = 16
sc.eevee.volumetric_tile_size = "2"; sc.eevee.volumetric_samples = 96; sc.eevee.volumetric_start = 6; sc.eevee.volumetric_end = 12
sc.eevee.use_volumetric_shadows = True
sc.render.resolution_x = sc.render.resolution_y = W * SS; sc.render.film_transparent = True
sc.view_settings.view_transform = "Standard"; sc.render.image_settings.color_mode = "RGBA"
sc.world = bpy.data.worlds.new("w"); sc.world.use_nodes = True; bg = sc.world.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.30, 0.23, 0.28, 1); bg.inputs[1].default_value = 0.55

bpy.ops.mesh.primitive_cube_add(size=1); dom = bpy.context.object; dom.scale = (4, 2.6, 4); bpy.ops.object.transform_apply(scale=True)
dom.modifiers.new("f", "FLUID").fluid_type = "DOMAIN"; d = dom.modifiers["f"].domain_settings
d.domain_type = "GAS"; d.resolution_max = RES; d.cache_directory = CACHE; d.cache_type = "ALL"; d.cache_frame_start, d.cache_frame_end = 1, LAST
d.vorticity = 0.5; d.alpha = 0.2; d.beta = 0.9; d.time_scale = 1.5
d.burning_rate = 0.7; d.flame_smoke = 2.2; d.flame_vorticity = 0.9; d.flame_ignition = 1.5; d.flame_max_temp = 2.6
d.use_adaptive_timesteps = True; d.cfl_condition = 3
for s in ("front", "back", "left", "right", "top", "bottom"): setattr(d, "use_collision_border_" + s, False)

# one ball of fuel that blows outward for two frames, and lumps thrown further that make the edge uneven
def lump(at, r, last, normal, way, fuel):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r, location=at); o = bpy.context.object
    o.modifiers.new("f", "FLUID").fluid_type = "FLOW"; f = o.modifiers["f"].flow_settings
    f.flow_type = "BOTH"; f.flow_behavior = "INFLOW"; f.fuel_amount = fuel; f.density = 1.4; f.smoke_color = (0.1, 0.1, 0.1); f.use_initial_velocity = True; f.velocity_factor = 0; f.velocity_normal = normal; f.velocity_coord = way
    for k, on in ((1, True), (last, True), (last + 1, False)): f.use_inflow = on; f.keyframe_insert("use_inflow", frame=k)
    o.hide_render = True
lump((0, 0, 0), 0.34, 2, 9, (0, 0, 0.6), 1.5); lump((0.03, 0, 0), 0.26, 7, 5, (0, 0, 0.4), 1.4)   # the second keeps its heart full
for i in range(15):
    a = (i + random.uniform(-0.3, 0.3)) / 15 * math.tau; v = (6.5, 11, 8.5)[i % 3] * random.uniform(0.85, 1.15)
    lump((0.30 * math.cos(a), random.uniform(-0.1, 0.1), 0.30 * math.sin(a)), random.uniform(0.10, 0.15), 3, 0, (v * math.cos(a), random.uniform(-2, 2), v * math.sin(a) + 1), 1.3)
bpy.ops.object.effector_add(type="TURBULENCE"); fo = bpy.context.object.field; fo.strength = 10; fo.size = 0.5; fo.noise = 1.5

m = bpy.data.materials.new("powder"); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear()
fl = n.new("ShaderNodeAttribute"); fl.attribute_name = "flame"; de = n.new("ShaderNodeAttribute"); de.attribute_name = "density"
ra = n.new("ShaderNodeValToRGB"); e = ra.color_ramp.elements
e[0].position = 0.03; e[0].color = (0, 0, 0, 1); e[1].position = 0.95; e[1].color = (1, 0.62, 0.16, 1)
for p, c in ((0.14, (0.50, 0.025, 0.002, 1)), (0.34, (1, 0.12, 0.006, 1)), (0.62, (1, 0.32, 0.03, 1))): q = e.new(p); q.color = c
st = n.new("ShaderNodeMath"); st.operation = "MULTIPLY"; st.inputs[1].default_value = float(os.environ.get("FIRE", 70))
sh = n.new("ShaderNodeMapRange"); sh.inputs[1].default_value = 0.06; sh.inputs[2].default_value = 0.8; sh.inputs[3].default_value = 0; sh.inputs[4].default_value = float(os.environ.get("SMOKE", 42))
ad = n.new("ShaderNodeMath"); ad.operation = "MULTIPLY_ADD"; ad.inputs[1].default_value = 9
pv = n.new("ShaderNodeVolumePrincipled"); pv.inputs["Color"].default_value = (0.33, 0.21, 0.19, 1); pv.inputs["Anisotropy"].default_value = 0.1; pv.inputs["Density Attribute"].default_value = ""
ou = n.new("ShaderNodeOutputMaterial")
l.new(fl.outputs["Fac"], ra.inputs[0]); l.new(fl.outputs["Fac"], st.inputs[0]); l.new(ra.outputs[0], pv.inputs["Emission Color"]); l.new(st.outputs[0], pv.inputs["Emission Strength"])
l.new(de.outputs["Fac"], sh.inputs[0]); l.new(fl.outputs["Fac"], ad.inputs[0]); l.new(sh.outputs[0], ad.inputs[2]); l.new(ad.outputs[0], pv.inputs["Density"]); l.new(pv.outputs[0], ou.inputs["Volume"])
dom.data.materials.append(m)

def sun(rot, col, p):
    q = bpy.data.lights.new("s", "SUN"); q.color = col; q.energy = p; o = bpy.data.objects.new("s", q); o.rotation_euler = [math.radians(x) for x in rot]; sc.collection.objects.link(o)
sun((50, 0, -40), (1, 0.80, 0.62), 26); sun((-62, 0, -30), (0.62, 0.42, 1), 6)
cam = bpy.data.cameras.new("c"); cam.type = "ORTHO"; cam.ortho_scale = 4.0; co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co
co.location = (0, -9, 0); co.rotation_euler = (math.pi / 2, 0, 0)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(RAW, "powder.blend"))
with bpy.context.temp_override(object=dom, active_object=dom, selected_objects=[dom]):
    bpy.context.view_layer.objects.active = dom; bpy.ops.fluid.bake_all()

sheet = np.zeros((ROWS * W, COLS * W, 4), np.float32); g = np.linspace(-1, 1, W); rad = np.sqrt(g[None] ** 2 + g[:, None] ** 2)
for i, f in enumerate(TAKE):
    sc.frame_set(f); path = os.path.join(RAW, "f%02d.png" % f); sc.render.filepath = path; bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(path); px = np.array(im.pixels[:], np.float32).reshape(W * SS, W * SS, 4)[::-1]; bpy.data.images.remove(im)
    c = np.concatenate([px[..., :3] * px[..., 3:], px[..., 3:]], -1).reshape(W, SS, W, SS, 4).mean((1, 3)); a = c[..., 3:]
    rgb = np.clip(c[..., :3] / np.maximum(a, 1e-3), 0, 1); a = np.clip(a * 1.08 - 0.02, 0, 1) * np.clip((1 - rad) / 0.10, 0, 1)[..., None]   # nothing is cut by the cell
    if i >= 7: a = a * (0.80, 0.56, 0.30)[i - 7]
    print("frame", f, "alpha %.3f" % a.mean(), "edge %.3f" % a[:, :6].max()); r, q = divmod(i, COLS); sheet[r * W:(r + 1) * W, q * W:(q + 1) * W] = np.concatenate([rgb, a], -1)
im = bpy.data.images.new("sheet", COLS * W, ROWS * W, alpha=True); im.pixels = sheet[::-1].ravel(); im.file_format = "PNG"
for p in (os.path.join(RAW, "sheet.png"), os.path.join(OUT, "flip-powder.png")): im.filepath_raw = p; im.save()
shutil.rmtree(CACHE, ignore_errors=True)
print("flip-powder %dx%d" % (COLS * W, ROWS * W))
