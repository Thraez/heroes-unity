"""Thorne's Gate Slam: one board cell of the gate he splits. A square of bark boards takes the blow from above and bursts to both sides.

The boards are rigid bodies: cut with the grain, pushed out from the seam for two frames, then left to Blender's physics (they knock
into each other, turn and fall). The light in the seam is sap. The game plays it once for each gem down the column (GateRift.cs).

    blender -b --factory-startup --python gate_split.py -- <work folder> <folder of the painted art>
    python gate_split_pack.py <work folder> <Resources/VFX>
"""
import bpy, bmesh, sys, os, math
import numpy as np
from mathutils import Vector

WORK, ART = sys.argv[sys.argv.index("--") + 1:][:2]
os.makedirs(WORK, exist_ok=True)
rng = np.random.default_rng(29)
FRAMES, WIDE, PX = 12, 2.3, 512          # frames kept, width of the picture in cells, size of a render

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.render.engine = "BLENDER_EEVEE"; sc.eevee.taa_render_samples = 16; sc.render.film_transparent = True
sc.view_settings.view_transform = "Standard"; sc.render.image_settings.color_mode = "RGBA"
sc.render.resolution_x = sc.render.resolution_y = PX; sc.render.fps = 24
sc.world = bpy.data.worlds.new("w"); sc.world.color = (0.30, 0.28, 0.34)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = "ORTHO"; cam.data.ortho_scale = WIDE; cam.location = (0, 0, 8)
for name, way, power in (("key", (-0.5, 0.8, 0.8), 3.4), ("rim", (0.9, -0.1, 0.35), 1.4)):
    L = bpy.data.objects.new(name, bpy.data.lights.new(name, "SUN")); L.data.energy = power; L.data.angle = 0.08
    L.rotation_euler = Vector(way).to_track_quat("Z", "Y").to_euler(); sc.collection.objects.link(L)

img = bpy.data.images.load(os.path.join(ART, "chat-bark-ridge-clean.png")); IW, IH = img.size
CX, CY, CS = 512, 706, 236               # a square of plain bark in the painting: left, top, side, in pixels


def lit(name, colour=None):
    """Painted colour times light, as in bark_plate.py, so it sits beside the plates."""
    m = bpy.data.materials.new(name); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear()
    out = n.new("ShaderNodeOutputMaterial"); em = n.new("ShaderNodeEmission"); df = n.new("ShaderNodeBsdfDiffuse"); df.inputs["Color"].default_value = (0.85, 0.85, 0.85, 1)
    rgb = n.new("ShaderNodeShaderToRGB"); mul = n.new("ShaderNodeMix"); mul.data_type = "RGBA"; mul.blend_type = "MULTIPLY"; mul.inputs[0].default_value = 1
    l.new(df.outputs[0], rgb.inputs[0]); l.new(rgb.outputs[0], mul.inputs[6])
    if colour is None: t = n.new("ShaderNodeTexImage"); t.image = img; l.new(t.outputs[0], mul.inputs[7])
    else: mul.inputs[7].default_value = (*colour, 1)
    l.new(mul.outputs[2], em.inputs[0]); em.inputs[1].default_value = 1.25; l.new(em.outputs[0], out.inputs[0]); return m


bark, wood = lit("bark"), lit("wood", (0.30, 0.135, 0.055))
sap = bpy.data.materials.new("sap"); sap.use_nodes = True; n = sap.node_tree.nodes; n.clear()
sap_e = n.new("ShaderNodeEmission"); o = n.new("ShaderNodeOutputMaterial"); sap.node_tree.links.new(sap_e.outputs[0], o.inputs[0])


def clip(poly, a, b):
    """The part of a polygon nearer to seed a than to seed b, counted along the grain at half length."""
    k = np.array([1.0, 0.36]); mid = (a + b) / 2; way = (b - a) * k; out = []
    for i in range(len(poly)):
        p, q = poly[i - 1], poly[i]; dp, dq = ((p - mid) * way).sum(), ((q - mid) * way).sum()
        if (dp < 0) != (dq < 0): out.append(p + (q - p) * dp / (dp - dq))
        if dq < 0: out.append(q)
    return out


H = 0.47
seeds = np.array([[rng.uniform(-H, H), rng.uniform(-H, H)] for _ in range(30)])
for _ in range(6):                        # even them out a little
    for i in range(len(seeds)):
        d = (seeds[i] - np.delete(seeds, i, 0)) * (1, 0.5); r = np.hypot(*d.T); j = r.argmin(); seeds[i] = np.clip(seeds[i] + d[j] / r[j] * 0.02, -H, H)
bpy.ops.rigidbody.world_add(); sc.gravity = (0, -9.0, 0); sc.rigidbody_world.substeps_per_frame = 30; sc.rigidbody_world.solver_iterations = 20
pieces = []
for i, s in enumerate(seeds):
    poly = [np.array(p) for p in ((-H, -H), (H, -H), (H, H), (-H, H))]
    for j, t in enumerate(seeds):
        if j != i and len(poly) > 2: poly = clip(poly, s, t)
    if len(poly) < 3: continue
    rough = []                            # torn ends: more points on each side, moved about
    for a, b in zip(poly, poly[1:] + poly[:1]):
        k = max(1, int(np.hypot(*(b - a)) / 0.07))
        for u in range(k): rough.append(a + (b - a) * u / k + (rng.normal(0, 0.011, 2) if u else 0))
    P = np.array(rough); mid = P.mean(0); P = mid + (P - mid) * 0.965; thick = 0.022 + 0.018 * rng.uniform()
    bm = bmesh.new(); top = [bm.verts.new((*(p - mid), thick)) for p in P]; low = [bm.verts.new((*(p - mid) * 0.94, -thick)) for p in P]
    uv = bm.loops.layers.uv.new(); face = bm.faces.new(top); face.material_index = 0
    back = bm.faces.new(low[::-1]); back.material_index = 0
    for a in range(len(P)): f = bm.faces.new((top[a], low[a], low[(a + 1) % len(P)], top[(a + 1) % len(P)])); f.material_index = 1
    for l in list(face.loops) + list(back.loops):
        x, y = l.vert.co.x + mid[0], l.vert.co.y + mid[1]; l[uv].uv = ((CX + (x + 0.5) * CS) / IW, 1 - (CY + (0.5 - y) * CS) / IH)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new("b%d" % i); bm.to_mesh(me); bm.free(); me.materials.append(bark); me.materials.append(wood)
    ob = bpy.data.objects.new("b%d" % i, me); sc.collection.objects.link(ob); bpy.context.view_layer.objects.active = ob; ob.location = (*mid, 0)
    bpy.ops.object.select_all(action="DESELECT"); ob.select_set(True); bpy.ops.rigidbody.object_add(); rb = ob.rigid_body
    rb.type = "ACTIVE"; rb.collision_shape = "CONVEX_HULL"; rb.mass = 0.2 + len(P) * 0.02; rb.friction = 0.4; rb.restitution = 0.25; rb.linear_damping = 0.12; rb.angular_damping = 0.1; rb.collision_margin = 0.002
    # the push: carried by hand for two frames, then physics has it, with the speed it had
    side = 1 if mid[0] >= 0 else -1; near = 1 - abs(mid[0]) / H
    v = np.array([side * (1.0 + 1.9 * near) + rng.normal(0, 0.35), 0.5 + 1.3 * rng.uniform() + 0.8 * mid[1], 0.6 + 1.6 * rng.uniform()]) / sc.render.fps
    w = np.array([rng.normal(0, 2), side * (1.5 + 2.5 * rng.uniform()), -side * (2 + 6 * rng.uniform())]) / sc.render.fps
    rb.kinematic = True; rb.keyframe_insert("kinematic", frame=1); rb.kinematic = True; rb.keyframe_insert("kinematic", frame=3); rb.kinematic = False; rb.keyframe_insert("kinematic", frame=4)
    for f in (1, 2, 3, 4):
        k = max(0, f - 1); ob.location = (mid[0] + v[0] * k, mid[1] + v[1] * k, v[2] * k); ob.rotation_euler = tuple(w * k); ob.keyframe_insert("location", frame=f); ob.keyframe_insert("rotation_euler", frame=f)
    pieces.append(ob)

# the seam: a jagged strip of light behind the boards, brightest as they part
ys = np.linspace(-0.5, 0.5, 13); xs = np.where(np.arange(13) % 2, 1, -1) * 0.014 + rng.normal(0, 0.012, 13)
me = bpy.data.meshes.new("seam"); me.from_pydata([(xs[i] + s * 0.03 * (1 - abs(2 * ys[i]) ** 3), ys[i], -0.3) for i in range(13) for s in (-1, 1)], [], [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(12)]); me.materials.append(sap)
seam = bpy.data.objects.new("seam", me); sc.collection.objects.link(seam)

for f in range(1, FRAMES + 2):
    sc.frame_set(f)
    if f == 1: continue                   # whole: the game shows the real gem until then
    k = (f - 2) / (FRAMES - 1); fade = max(0, 1 - max(0, k - 0.45) / 0.55)
    dg = bpy.context.evaluated_depsgraph_get(); at = [ob.evaluated_get(dg).matrix_world.copy() for ob in pieces]
    for ob, m in zip(pieces, at): ob.scale = (1, 1, 1)
    seam.scale = (1 + 9 * k, 1, 1); seam.hide_render = k > 0.2
    sap_e.inputs[0].default_value = (0.75, 1.0, 0.30, 1); sap_e.inputs[1].default_value = 1.9 * max(0.3, 1 - k / 0.3)
    for j, ob in enumerate(pieces): ob.delta_scale = (max(0.001, min(1, fade * (1.2 + 0.5 * (j % 3)))),) * 3   # small ones are gone first
    sc.render.filepath = os.path.join(WORK, "split-%02d.png" % (f - 2)); bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(WORK, "gate_split.blend"))
