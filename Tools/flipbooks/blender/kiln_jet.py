"""The fire that leaves Vessa's kiln: a real gas simulation (Mantaflow). Burning fuel shoots up out of the crown for a few
frames, rolls over at its head and tears off. Bright on black, its foot in the middle of the bottom edge.

    blender -b --python kiln_jet.py -- [raw folder] [out folder]     bakes, renders and packs flip-kiln-jet.png (6 x 2 cells of 168 x 224)
"""
import bpy, os, shutil, sys
import numpy as np

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
HERE = os.path.dirname(os.path.abspath(__file__))
RAW = args[0] if args else os.path.join(os.path.expanduser("~"), "Documents", "heroes-art-raw", "vfx-3", "kiln-jet")
OUT = os.path.abspath(args[1] if len(args) > 1 else os.path.join(HERE, "..", "..", "..", "Assets", "Heroes", "Resources", "VFX"))
W, H, SS, COLS, ROWS = 168, 224, 2, 6, 2
TAKE = (3, 4, 5, 6, 7, 8, 9, 10, 11, 13, 14, 16)   # the last ones thin out fast
RES, LAST = 128, 18
CACHE = os.path.join(RAW, "cache"); shutil.rmtree(CACHE, ignore_errors=True); os.makedirs(CACHE)

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene; sc.frame_start, sc.frame_end = 1, LAST; sc.render.fps = 30
sc.render.engine = "BLENDER_EEVEE"; sc.eevee.taa_render_samples = 16
sc.eevee.volumetric_tile_size = "2"; sc.eevee.volumetric_samples = 96; sc.eevee.volumetric_start = 5; sc.eevee.volumetric_end = 13
sc.render.resolution_x, sc.render.resolution_y = W * SS, H * SS
sc.view_settings.view_transform = "Standard"
sc.world = bpy.data.worlds.new("w"); sc.world.use_nodes = True; sc.world.node_tree.nodes["Background"].inputs[1].default_value = 0

# the box of air: 3 wide, 3 deep, 4 tall (the cell shows its middle)
bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 2)); dom = bpy.context.object; dom.scale = (3, 1.8, 4)
bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
dom.modifiers.new("f", "FLUID").fluid_type = "DOMAIN"; d = dom.modifiers["f"].domain_settings
d.domain_type = "GAS"; d.resolution_max = RES; d.cache_directory = CACHE; d.cache_type = "ALL"
d.cache_frame_start, d.cache_frame_end = 1, LAST
d.vorticity = 0.35; d.alpha = 0.6; d.beta = 1.6; d.time_scale = 1.6
d.burning_rate = 0.62; d.flame_smoke = 0.3; d.flame_vorticity = 0.9; d.flame_ignition = 1.6; d.flame_max_temp = 3.0
d.use_adaptive_timesteps = True; d.cfl_condition = 3
for s in ("front", "back", "left", "right", "top"): setattr(d, "use_collision_border_" + s, False)

# the mouth of the kiln blows for a few frames; a second, slanted one a moment later breaks the symmetry
def mouth(x, r, a, b, v, side, fuel):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r, location=(x, 0, 0.18)); o = bpy.context.object
    o.modifiers.new("f", "FLUID").fluid_type = "FLOW"; f = o.modifiers["f"].flow_settings
    f.flow_type = "FIRE"; f.flow_behavior = "INFLOW"; f.fuel_amount = fuel; f.use_initial_velocity = True; f.velocity_factor = 0; f.velocity_coord = (side, 0.15, v)
    for k, on in ((1, a <= 1), (a, True), (b, False)): f.use_inflow = on; f.keyframe_insert("use_inflow", frame=k)
    o.hide_render = True
    return f
mouth(0.0, 0.27, 1, 9, 17.0, 0.6, 1.5); mouth(-0.14, 0.17, 4, 11, 13.0, -2.6, 1.3); mouth(0.16, 0.14, 6, 12, 11.0, 2.8, 1.3)
tex = bpy.data.textures.new("t", "CLOUDS"); tex.noise_scale = 0.35
bpy.ops.object.effector_add(type="TURBULENCE", location=(0, 0, 2)); fo = bpy.context.object.field; fo.strength = 9; fo.size = 0.6; fo.noise = 1.5

# fire colours from the flame itself: dark red edge, orange, yellow, a pale heart
m = bpy.data.materials.new("fire"); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear()
at = n.new("ShaderNodeAttribute"); at.attribute_name = "flame"
ra = n.new("ShaderNodeValToRGB"); e = ra.color_ramp.elements
e[0].position = 0.02; e[0].color = (0, 0, 0, 1); e[1].position = 0.95; e[1].color = (1, 0.52, 0.09, 1)
for p, c in ((0.12, (0.45, 0.018, 0.001, 1)), (0.35, (1, 0.09, 0.004, 1)), (0.62, (1, 0.27, 0.02, 1))): q = e.new(p); q.color = c
st = n.new("ShaderNodeMath"); st.operation = "MULTIPLY"; st.inputs[1].default_value = float(os.environ.get("JET", 2.6))
em = n.new("ShaderNodeEmission"); ou = n.new("ShaderNodeOutputMaterial")
l.new(at.outputs["Fac"], ra.inputs[0]); l.new(at.outputs["Fac"], st.inputs[0]); l.new(ra.outputs[0], em.inputs[0]); l.new(st.outputs[0], em.inputs[1]); l.new(em.outputs[0], ou.inputs["Volume"])
dom.data.materials.append(m)

cam = bpy.data.cameras.new("c"); cam.type = "ORTHO"; cam.ortho_scale = 4.0; co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co
co.location = (0, -9, 2.05); co.rotation_euler = (1.5707963, 0, 0)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(RAW, "kiln-jet.blend"))
with bpy.context.temp_override(object=dom, active_object=dom, selected_objects=[dom]):
    bpy.context.view_layer.objects.active = dom; bpy.ops.fluid.bake_all()

sheet = np.zeros((ROWS * H, COLS * W, 4), np.float32); sheet[..., 3] = 1
for i in range(COLS * ROWS):
    f = TAKE[i]; sc.frame_set(f); path = os.path.join(RAW, "f%02d.png" % f); sc.render.filepath = path; bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(path); px = np.array(im.pixels[:], np.float32).reshape(H * SS, W * SS, 4)[::-1, :, :3]; bpy.data.images.remove(im)
    c = px.reshape(H, SS, W, SS, 3).mean((1, 3)); c = np.clip((c - 0.02) * (1.30, 1.02, 0.62), 0, 1)
    # nothing may be cut by the cell: the sides and the top fade over the last pixels (the foot is hidden by the kiln)
    x = np.minimum(np.arange(W), np.arange(W)[::-1]) / 14.0; y = np.arange(H) / 44.0
    c *= np.clip(x, 0, 1)[None, :, None] * np.clip(y, 0, 1)[:, None, None]
    print("frame", f, "mean %.3f" % c.mean()); r, q = divmod(i, COLS); sheet[r * H:(r + 1) * H, q * W:(q + 1) * W, :3] = c
im = bpy.data.images.new("sheet", COLS * W, ROWS * H, alpha=False); im.pixels = sheet[::-1].ravel()
for p in (os.path.join(RAW, "sheet.png"), os.path.join(OUT, "flip-kiln-jet.png")): im.filepath_raw = p; im.file_format = "PNG"; im.save()
shutil.rmtree(CACHE, ignore_errors=True)
print("flip-kiln-jet %dx%d" % (COLS * W, ROWS * H))
