"""Vessa's piece (Anvil): the anvil and the hammer that forge a blast where her medallion stood. Two still cut-outs that the
game moves (HeroPieceFx "anvil"), painted like her kiln (kiln.py): iron with a gold edge and a hot face.

    blender -b --python anvil.py -- [raw folder] [out folder]     renders and packs vessa-anvil.png (2 x 1 cells of 128)
"""
import bpy, math, os, sys
import numpy as np
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
HERE = os.path.dirname(os.path.abspath(__file__))
RAW = args[0] if args else os.path.join(os.path.expanduser("~"), "Documents", "heroes-art-raw", "vfx-3", "anvil")
OUT = args[1] if len(args) > 1 else os.path.join(HERE, "..", "..", "..", "Assets", "Heroes", "Resources", "VFX")
os.makedirs(RAW, exist_ok=True); C, SS = 128, 4

bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
sc.render.engine = "BLENDER_EEVEE"; sc.eevee.taa_render_samples = 32; sc.render.film_transparent = True; sc.view_settings.view_transform = "Standard"
sc.render.resolution_x = sc.render.resolution_y = C * SS; sc.render.image_settings.color_mode = "RGBA"
sc.world = bpy.data.worlds.new("w"); sc.world.use_nodes = True; bg = sc.world.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.22, 0.16, 0.26, 1); bg.inputs[1].default_value = 0.7


def mat(name, col, rough, metal, glow=None):
    m = bpy.data.materials.new(name); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; b = n["Principled BSDF"]
    b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    t = n.new("ShaderNodeTexNoise"); t.inputs["Scale"].default_value = 7; r = n.new("ShaderNodeValToRGB"); g = n.new("ShaderNodeTexCoord"); l.new(g.outputs["Object"], t.inputs["Vector"])
    r.color_ramp.elements[0].position = 0.35; r.color_ramp.elements[0].color = (*[c * 0.55 for c in col], 1); r.color_ramp.elements[1].position = 0.65; r.color_ramp.elements[1].color = (*[min(1, c * 1.3) for c in col], 1)
    l.new(t.outputs[0], r.inputs[0]); l.new(r.outputs[0], b.inputs["Base Color"])
    if glow: b.inputs["Emission Color"].default_value = (*glow, 1); b.inputs["Emission Strength"].default_value = 1.0
    return m


IRON = mat("iron", (0.13, 0.095, 0.105), 0.42, 0.55); GOLD = mat("gold", (0.85, 0.42, 0.11), 0.35, 0.6); WOOD = mat("wood", (0.22, 0.07, 0.035), 0.7, 0); HOT = mat("hot", (1, 0.3, 0.04), 0.6, 0, (1.0, 0.24, 0.02))
INK = bpy.data.materials.new("ink"); INK.use_nodes = True; INK.node_tree.nodes.clear(); e = INK.node_tree.nodes.new("ShaderNodeEmission"); e.inputs[0].default_value = (0.012, 0.004, 0.008, 1)
o = INK.node_tree.nodes.new("ShaderNodeOutputMaterial"); INK.node_tree.links.new(e.outputs[0], o.inputs[0]); INK.use_backface_culling = True


def solid(name, verts, faces, m, bevel=0.03, group=None):
    me = bpy.data.meshes.new(name); me.from_pydata(verts, [], faces); me.update(); ob = bpy.data.objects.new(name, me); sc.collection.objects.link(ob); me.materials.append(m); me.materials.append(INK)
    b = ob.modifiers.new("b", "BEVEL"); b.width = bevel; b.segments = 3; b.limit_method = "ANGLE"
    s = ob.modifiers.new("i", "SOLIDIFY"); s.thickness = 0.03; s.offset = 1; s.use_flip_normals = True; s.material_offset = 1; s.use_rim = False
    group.append(ob); return ob


def loft(name, rings, m, bevel, group):
    """Rings of (z, x0, x1, half depth), joined from the bottom up."""
    v = []; f = [(3, 2, 1, 0)]
    for (z, x0, x1, d) in rings: v += [(x0, -d, z), (x1, -d, z), (x1, d, z), (x0, d, z)]
    for i in range(len(rings) - 1):
        for q in range(4): f.append((i * 4 + q, i * 4 + (q + 1) % 4, i * 4 + 4 + (q + 1) % 4, i * 4 + 4 + q))
    k = len(rings) * 4 - 4; f.append((k, k + 1, k + 2, k + 3)); return solid(name, v, f, m, bevel, group)


anvil, hammer = [], []
loft("foot", [(-0.72, -0.58, 0.58, 0.40), (-0.54, -0.55, 0.55, 0.38), (-0.36, -0.27, 0.27, 0.22), (-0.08, -0.25, 0.25, 0.21), (0.10, -0.44, 0.46, 0.30)], IRON, 0.035, anvil)
loft("trim", [(-0.60, -0.60, 0.60, 0.42), (-0.52, -0.59, 0.59, 0.41)], GOLD, 0.015, anvil)
loft("top", [(0.08, -0.46, 0.60, 0.31), (0.36, -0.50, 0.66, 0.33)], IRON, 0.03, anvil)
loft("face", [(0.34, -0.42, 0.60, 0.27), (0.41, -0.42, 0.60, 0.27)], HOT, 0.02, anvil)
v, f = [], []; N = 14   # the horn
for i in range(7):
    q = i / 6; r = 0.15 * (1 - q) ** 0.65 + 0.004
    for k in range(N): a = k / N * math.tau; v.append((-0.44 - 0.46 * q, 0.95 * r * math.cos(a) * 1.5, 0.22 + 0.05 * q + r * math.sin(a)))
for i in range(6):
    for k in range(N): f.append((i * N + k, i * N + (k + 1) % N, i * N + N + (k + 1) % N, i * N + N + k))
f += [tuple(range(N))[::-1], tuple(6 * N + k for k in range(N))]; h = solid("horn", v, f, IRON, 0.005, anvil); [setattr(p, "use_smooth", True) for p in h.data.polygons]

loft("head", [(-0.06, -0.80, -0.36, 0.20), (0.62, -0.80, -0.36, 0.20)], IRON, 0.05, hammer)
loft("rim", [(0.44, -0.82, -0.34, 0.22), (0.52, -0.82, -0.34, 0.22)], GOLD, 0.015, hammer); loft("rim2", [(0.04, -0.82, -0.34, 0.22), (0.12, -0.82, -0.34, 0.22)], GOLD, 0.015, hammer)
loft("hot", [(-0.13, -0.77, -0.39, 0.17), (-0.05, -0.79, -0.37, 0.19)], HOT, 0.02, hammer)
loft("shaft", [(0.23, -0.40, 0.84, 0.05), (0.35, -0.40, 0.84, 0.05)], WOOD, 0.03, hammer); loft("grip", [(0.21, 0.52, 0.86, 0.07), (0.37, 0.52, 0.86, 0.07)], IRON, 0.03, hammer); loft("cap", [(0.20, 0.80, 0.90, 0.08), (0.38, 0.80, 0.90, 0.08)], GOLD, 0.02, hammer)


def light(kind, loc, rot, col, e, size=0.2):
    d = bpy.data.lights.new("l", kind); d.color = col; d.energy = e
    if kind == "SUN": d.angle = size
    ob = bpy.data.objects.new("l", d); ob.location = loc; ob.rotation_euler = [math.radians(x) for x in rot]; sc.collection.objects.link(ob)
light("SUN", (0, 0, 0), (46, 0, -38), (1, 0.86, 0.7), 3.8); light("SUN", (0, 0, 0), (-60, 0, -30), (0.62, 0.42, 1), 3.0); light("POINT", (0.1, -0.6, 0.7), (0, 0, 0), (1, 0.36, 0.07), 22)
cam = bpy.data.cameras.new("c"); cam.type = "ORTHO"; cam.ortho_scale = 2.0; co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co; t = math.radians(16)
sheet = np.zeros((C, C * 2, 4), np.float32)
for i, (show, hide, mid) in enumerate(((anvil, hammer, (-0.08, -0.17)), (hammer, anvil, (0.03, 0.25)))):
    for ob in show: ob.hide_render = False
    for ob in hide: ob.hide_render = True
    co.location = (mid[0], -6 * math.cos(t), mid[1] + 6 * math.sin(t)); co.rotation_euler = (math.pi / 2 - t, 0, 0)
    p = os.path.join(RAW, "part%d.png" % i); sc.render.filepath = p; bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(p); px = np.array(im.pixels[:], np.float32).reshape(C * SS, C * SS, 4)[::-1]; px = np.concatenate([px[..., :3] * px[..., 3:], px[..., 3:]], -1)
    s = px.reshape(C, SS, C, SS, 4).mean((1, 3)); s[..., :3] /= np.maximum(s[..., 3:], 1e-4); sheet[:, i * C:(i + 1) * C] = s
im = bpy.data.images.new("sheet", C * 2, C, alpha=True); im.pixels = np.clip(sheet, 0, 1)[::-1].ravel()
for p in (os.path.join(RAW, "sheet.png"), os.path.join(os.path.abspath(OUT), "vessa-anvil.png")): im.filepath_raw = p; im.file_format = "PNG"; im.save()
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(RAW, "anvil.blend")); print("vessa-anvil done")
