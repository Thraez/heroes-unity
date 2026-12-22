"""Bark that climbs a board column: two roots wound round each other, running up as one wave with a tip and a tail.

A cell of the sheet is one cell of the board. The shape repeats from cell to cell and the wave takes five frames to cross
one, so the game stacks the sheet up the column, each cell five frames after the one below, and it reads as one long root.

    blender -b --factory-startup --python bark_root.py -- <work folder> <folder with grove-leaf.png>
"""
import bpy, sys, os, math
import numpy as np
from mathutils import Vector

WORK, ART = sys.argv[sys.argv.index("--") + 1:][:2]
os.makedirs(WORK, exist_ok=True)
FRAMES, CROSS, LONG = 16, 5.0, 1.35      # frames, frames to cross a cell, length of the wave in cells
W = 0.52                                 # width of a picture against its height
TAU = 2 * math.pi

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.render.engine = "BLENDER_EEVEE"; sc.eevee.taa_render_samples = 16; sc.render.film_transparent = True
sc.view_settings.view_transform = "Standard"; sc.render.image_settings.color_mode = "RGBA"
sc.render.resolution_x, sc.render.resolution_y = 312, 600
sc.world = bpy.data.worlds.new("w"); sc.world.color = (0.40, 0.37, 0.44)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = "ORTHO"; cam.data.ortho_scale = 1; cam.location = (0, 0.5, 5)
for name, way, power in (("key", (-0.6, 0.5, 0.8), 3.8), ("rim", (0.95, 0.1, 0.25), 1.3)):
    L = bpy.data.objects.new(name, bpy.data.lights.new(name, "SUN")); L.data.energy = power; L.data.angle = 0.05
    L.rotation_euler = Vector(way).to_track_quat("Z", "Y").to_euler(); sc.collection.objects.link(L)


def material(name, image=None):
    m = bpy.data.materials.new(name); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear()
    out = n.new("ShaderNodeOutputMaterial"); em = n.new("ShaderNodeEmission"); df = n.new("ShaderNodeBsdfDiffuse"); rgb = n.new("ShaderNodeShaderToRGB")
    mul = n.new("ShaderNodeMix"); mul.data_type = "RGBA"; mul.blend_type = "MULTIPLY"; mul.inputs[0].default_value = 1
    l.new(df.outputs[0], rgb.inputs[0]); l.new(rgb.outputs[0], mul.inputs[6]); l.new(mul.outputs[2], em.inputs[0]); l.new(em.outputs[0], out.inputs[0])
    if image is None:
        a = n.new("ShaderNodeAttribute"); a.attribute_name = "col"; l.new(a.outputs[0], mul.inputs[7])
        g = n.new("ShaderNodeAttribute"); g.attribute_name = "sap"; add = n.new("ShaderNodeAddShader"); e2 = n.new("ShaderNodeEmission")
        l.new(g.outputs[0], e2.inputs[0]); l.new(em.outputs[0], add.inputs[0]); l.new(e2.outputs[0], add.inputs[1]); l.new(add.outputs[0], out.inputs[0])
    else:
        t = n.new("ShaderNodeTexImage"); t.image = image; l.new(t.outputs[0], mul.inputs[7]); mix = n.new("ShaderNodeMixShader"); tr = n.new("ShaderNodeBsdfTransparent")
        l.new(t.outputs[1], mix.inputs[0]); l.new(tr.outputs[0], mix.inputs[1]); l.new(em.outputs[0], mix.inputs[2]); l.new(mix.outputs[0], out.inputs[0])
    return m


BARK = material("bark"); LEAF = material("leaf", bpy.data.images.load(os.path.join(ART, "grove-leaf.png")))
DARK, MID, LIGHT = np.array([0.036, 0.016, 0.010]), np.array([0.155, 0.066, 0.034]), np.array([0.42, 0.21, 0.09])
MOSS_D, MOSS_L = np.array([0.07, 0.12, 0.008]), np.array([0.42, 0.52, 0.03])


def smooth(a, b, x): x = np.clip((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x)


def wave(y, tip):
    """Share of the full thickness at height y when the tip is at tip: a point, a swelling, and a tail that thins out."""
    d = tip - y
    return smooth(0, 0.30, d) * (1 - smooth(LONG - 0.55, LONG, d))


def mesh(name, v, f, mat, col=None, sap=None, uv=None):
    me = bpy.data.meshes.new(name); me.from_pydata(v.tolist(), [], f); me.materials.append(mat)
    for key, x in (("col", col), ("sap", sap)):
        if x is not None: me.color_attributes.new(key, "FLOAT_COLOR", "POINT").data.foreach_set("color", np.concatenate([x, np.ones((len(x), 1))], 1).astype(np.float32).ravel())
    if uv is not None:
        lay = me.uv_layers.new()
        for p in me.polygons:
            for li in p.loop_indices: lay.data[li].uv = uv[me.loops[li].vertex_index]
    for p in me.polygons: p.use_smooth = True
    ob = bpy.data.objects.new(name, me); sc.collection.objects.link(ob); return ob


def strand(k, tip):
    """One root: it goes round once in a cell. Everything along y repeats after 1."""
    ny, na = 300, 48; y = np.linspace(-0.25, 1.25, ny)[:, None]; a = np.linspace(0, TAU, na, endpoint=False)[None, :]
    phase = (0, math.pi, 1.9)[k]; far = (0.072, 0.072, 0.105)[k]; thick = (0.082, 0.070, 0.030)[k]; turns = (1, 1, -1)[k]
    g = wave(y, tip); th = TAU * turns * y + phase
    cx = far * np.sin(th) * (0.4 + 0.6 * g) + 0.018 * np.sin(2 * TAU * y + k); cz = far * np.cos(th)
    # bark: ridges that run along the root and turn slowly round it, with knots
    n1 = np.sin(9 * a + 2 * TAU * y + 1.3 * np.sin(3 * TAU * y + 2 * a)); n2 = np.sin(17 * a - 3 * TAU * y + 2 * np.sin(5 * TAU * y - 3 * a + k)); knot = np.sin(4 * TAU * y + 2 * a + k) * np.sin(3 * TAU * y - a)
    h = 0.55 * n1 + 0.3 * n2 + 0.35 * knot
    r = thick * g * (1 + 0.13 * h); x = cx + r * np.cos(a); z = cz + r * np.sin(a)
    v = np.stack([x, np.broadcast_to(y, x.shape), z], -1).reshape(-1, 3)
    i = np.arange(ny * na).reshape(ny, na); j = np.roll(i, -1, 1)
    f = np.stack([i[:-1], j[:-1], j[1:], i[1:]], -1)[(np.maximum(g[:-1], g[1:]) > 0.02)[:, 0]].reshape(-1, 4)
    t = np.clip(0.5 + 0.5 * h, 0, 1)[..., None]; col = np.where(t < 0.5, DARK + (MID - DARK) * t * 2, MID + (LIGHT - MID) * (t * 2 - 1))
    # moss on the upper left side in tufts
    tuft = smooth(0.15, 0.55, np.sin(a - 0.9) * 0.55 + 0.45 * np.sin(2 * TAU * y + k * 2.2) + 0.25 * np.sin(23 * a + 11 * TAU * y) + 0.2 * np.sin(13 * TAU * y - 7 * a) - 0.1)[..., None] * (k < 2)
    fine = (0.5 + 0.5 * np.sin(31 * a + 19 * TAU * y))[..., None]; col = col * (1 - tuft) + tuft * (MOSS_D + (MOSS_L - MOSS_D) * fine)
    # sap: bright in the grooves just behind the tip
    hot = np.exp(-((tip - y - 0.20) / 0.20) ** 2); sap = (smooth(0.35, 0.9, -h) * hot + 0.55 * np.exp(-((tip - y - 0.05) / 0.07) ** 2))[..., None] * np.array([0.40, 1.0, 0.05]) * 1.0
    return mesh("root", v, f, BARK, col.reshape(-1, 3), sap.reshape(-1, 3))


def leaves(tip):
    v, f, uv = [], [], []
    for n, (y0, side, size, cell) in enumerate([(0.10, 1, 0.20, 0), (0.36, -1, 0.17, 1), (0.60, 1, 0.16, 2), (0.84, -1, 0.21, 0)]):
        for lap in (-1, 0, 1):
            y = y0 + lap; g = float(wave(np.array(y), tip - 0.12))
            if g < 0.03: continue
            s = size * g ** 0.7; an = math.radians((62 if side > 0 else 118) - side * 38 * (1 - g)); at = np.array([side * 0.10, y, 0.17])
            u = np.array([math.cos(an), math.sin(an), 0.0]); w = np.array([-u[1], u[0], 0.0]); k = len(v)
            for a, b in ((0, -.5), (1, -.5), (1, .5), (0, .5)):
                v.append(at + u * s * a + w * s * b * side); uv.append(((cell + a) / 4, 0.5 + b))
            f.append((k, k + 1, k + 2, k + 3))
    return mesh("leaves", np.array(v), f, LEAF, uv=uv) if f else None


for fr in range(FRAMES):
    tip = (fr + 0.5) / CROSS; made = [strand(k, tip) for k in range(3)] + [leaves(tip)]
    sc.render.filepath = os.path.join(WORK, "root-%02d.png" % fr); bpy.ops.render.render(write_still=True)
    if fr == 7: bpy.ops.wm.save_as_mainfile(filepath=os.path.join(WORK, "bark_root.blend"))
    for ob in made:
        if ob: bpy.data.objects.remove(ob)
