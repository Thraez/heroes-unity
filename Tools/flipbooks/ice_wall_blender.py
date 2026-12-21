"""The ice wall's pieces (Lab 'icewall'), made and broken in Blender.

One piece of wall as long as one square, seen from straight above, lying along x. x = 0 is where two gems swap, so the wall is
thinnest there; x = -1 and 1 are the corners between four gems, where there is room for big crystals. Three layers, one round
the other: long crystals outside, slabs under them, a thin glowing core. Each layer is cut into chunks with random planes, and
Blender's rigid bodies throw the chunks when the layer goes. Nothing is painted by hand.

    "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P ice_wall_blender.py -- <frames folder>
    python ice_wall_pack.py <frames folder>

Frames: 0 to 7 it grows, 7 is three layers. 8 to 14 the crystals go, 14 is two layers. 15 to 21 the slabs go, 21 is one.
22 to 29 the core bursts. Presentation/Boss/IceWall.cs holds the same numbers.
"""
import bpy, bmesh, math, os, random, sys
from mathutils import Vector, Matrix

OUT = os.path.abspath(sys.argv[sys.argv.index("--") + 1])
os.makedirs(OUT, exist_ok=True)
W, H = 208, 128            # the cell in the sheet; 100 px of the game are one unit here
VIEW = 2.6                 # units across the cell
GROW = 8                   # frames of the rise
BREAKS = [(8, 7), (15, 7), (22, 8)]   # first frame, how many: crystals, slabs, core
SIM = 4                    # simulated frames for one drawn frame, at 120 a second
random.seed(22)
R = random.uniform

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene


def material():
    """Ice as a painter would do it: every facet one flat colour by where it faces, white on the edges that turn away, and
    thin bright cracks. No lamp and no noise, so 16 samples are enough and it matches the painted gems."""
    m = bpy.data.materials.new("ice"); m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links; n.clear()
    def node(kind, **kw):
        q = n.new(kind)
        for k, v in kw.items(): setattr(q, k, v)
        return q
    geo = node("ShaderNodeNewGeometry")
    dot = node("ShaderNodeVectorMath", operation="DOT_PRODUCT"); dot.inputs[1].default_value = Vector((-0.52, 0.52, 0.68)).normalized()
    l.new(geo.outputs["Normal"], dot.inputs[0])
    tex = node("ShaderNodeAttribute", attribute_name="stood")   # where the point stood in the whole wall, so cracks run on from chunk to chunk and fly with them
    vor = node("ShaderNodeTexVoronoi", feature="DISTANCE_TO_EDGE"); vor.inputs["Scale"].default_value = 3.6
    l.new(tex.outputs["Vector"], vor.inputs["Vector"])
    noise = node("ShaderNodeTexNoise"); noise.inputs["Scale"].default_value = 7
    l.new(tex.outputs["Vector"], noise.inputs["Vector"])
    add = node("ShaderNodeMath", operation="MULTIPLY_ADD"); add.inputs[1].default_value = 0.72; add.inputs[2].default_value = -0.10
    l.new(dot.outputs["Value"], add.inputs[0])
    streak = node("ShaderNodeMath", operation="MULTIPLY_ADD"); streak.inputs[1].default_value = 0.22
    l.new(noise.outputs[0], streak.inputs[0]); l.new(add.outputs[0], streak.inputs[2])
    info = node("ShaderNodeObjectInfo")          # each object's own lightness: the layers and the crack flash
    lift = node("ShaderNodeSeparateColor"); l.new(info.outputs["Color"], lift.inputs[0])
    s2 = node("ShaderNodeMath", operation="ADD"); l.new(streak.outputs[0], s2.inputs[0]); l.new(lift.outputs[0], s2.inputs[1])
    ramp = node("ShaderNodeValToRGB"); e = ramp.color_ramp.elements
    e[0].position, e[0].color = 0.18, (0.012, 0.07, 0.26, 1); e[1].position, e[1].color = 1.0, (0.95, 1, 1, 1)
    for p, c in ((0.42, (0.05, 0.28, 0.68, 1)), (0.62, (0.18, 0.62, 0.95, 1)), (0.82, (0.56, 0.90, 1, 1))): q = e.new(p); q.color = c
    l.new(s2.outputs[0], ramp.inputs[0])
    crack = node("ShaderNodeMapRange"); crack.inputs[1].default_value = 0.0; crack.inputs[2].default_value = 0.075; crack.inputs[3].default_value = 1; crack.inputs[4].default_value = 0
    l.new(vor.outputs["Distance"], crack.inputs[0])
    much = node("ShaderNodeMath", operation="MULTIPLY"); l.new(crack.outputs[0], much.inputs[0]); l.new(lift.outputs[1], much.inputs[1])
    mix = node("ShaderNodeMix", data_type="RGBA"); mix.inputs[7].default_value = (0.86, 1, 1, 1)
    l.new(much.outputs[0], mix.inputs[0]); l.new(ramp.outputs[0], mix.inputs[6])
    em = node("ShaderNodeEmission"); l.new(mix.outputs[2], em.inputs[0])
    o = node("ShaderNodeOutputMaterial"); l.new(em.outputs[0], o.inputs[0])
    return m


ICE = material()


def hull(points):
    bm = bmesh.new()
    for p in points: bm.verts.new(p)
    r = bmesh.ops.convex_hull(bm, input=bm.verts)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    return bm


def crystal(at, way, long, wide):
    """Six sides and a slanted point, along `way`."""
    way = Vector(way).normalized(); a = way.orthogonal().normalized(); b = way.cross(a); at = Vector(at); spin = R(0, 1.05); pts = []
    for i in range(6):
        t = spin + i * math.pi / 3; q = (a * math.cos(t) + b * math.sin(t)) * wide * R(0.85, 1.12)
        pts += [at + q * 0.75, at + way * long * R(0.52, 0.72) + q]
    pts.append(at + way * long + (a * R(-1, 1) + b * R(-1, 1)) * wide * 0.25)
    return hull(pts)


def slab(x0, x1, y0, y1, z0, z1, rough):
    return hull([Vector((x + R(-rough, rough), y + R(-rough, rough), z + R(-rough, rough))) for x in (x0, x1) for y in (y0, y1) for z in (z0, z1)]
                + [Vector(((x0 + x1) / 2 + R(-rough, rough), (y0 + y1) / 2 + R(-rough, rough), z1 + R(0.02, 0.07)))])


def cut(bm, times):
    """Splits a solid piece with a plane through it, `times` deep."""
    if times == 0: return [bm]
    mid = sum((v.co for v in bm.verts), Vector()) / len(bm.verts); no = Vector((R(-1, 1), R(-1, 1), R(-0.4, 0.4))).normalized(); out = []
    for side in (1, -1):
        half = bm.copy()
        r = bmesh.ops.bisect_plane(half, geom=half.verts[:] + half.edges[:] + half.faces[:], plane_co=mid, plane_no=no * side, clear_outer=True)
        if len(half.verts) < 4: continue
        out += cut(hull([v.co.copy() for v in half.verts]), times - 1)
    bm.free(); return out


layers = [[], [], []]


def keep(layer, bm, times, light, cracks):
    for part in cut(bm, times):
        me = bpy.data.meshes.new("c"); mid = sum((v.co for v in part.verts), Vector()) / len(part.verts)
        for v in part.verts: v.co -= mid
        bmesh.ops.recalc_face_normals(part, faces=part.faces); part.to_mesh(me); part.free(); me.materials.append(ICE)
        stood = me.attributes.new("stood", "FLOAT_VECTOR", "POINT")
        for i, v in enumerate(me.vertices): stood.data[i].vector = v.co + mid
        o = bpy.data.objects.new("c", me); o.location = mid; o.color = (light, cracks, 0, 1); scene.collection.objects.link(o)
        o["home"] = tuple(mid); o["light"] = light; o["cracks"] = cracks; layers[layer].append(o)


def reach(x, near, far): return near + far * abs(x) ** 1.6


# long crystals: they lean away from the crossing, big at the corners and short in the middle
for side in (1, -1):
    x = -1.08
    while x < 1.1:
        far = reach(x, 0.21, 0.36) * R(0.7, 1.12); lean = x * 0.8 + R(-0.45, 0.45)
        keep(0, crystal((x * 0.94, side * 0.03, -0.12), (lean, side, 0.16 + R(-0.05, 0.12)), far, 0.075 + 0.075 * abs(x)), 1, R(-0.12, 0.04), 0.2)
        x += R(0.12, 0.27)
# slabs over their roots: long, leaning over each other like broken ice pushed up
x = -1.1
while x < 0.98:
    step = min(R(0.3, 0.52), 1.12 - x); t = reach(x + step / 2, 0.115, 0.09); tip = R(-0.05, 0.05)
    keep(1, hull([Vector(p) for p in ((x - 0.05, tip, 0.0), (x + step * 0.2, t * R(0.8, 1.2), 0.03), (x + step * 0.75, t * R(0.7, 1.1), 0.06), (x + step + 0.05, -tip, 0.02),
                                      (x + step * 0.8, -t * R(0.8, 1.2), 0.03), (x + step * 0.25, -t * R(0.7, 1.1), 0.05), (x + step * R(0.35, 0.65), t * R(-0.4, 0.4), R(0.16, 0.24)),
                                      (x + step * 0.2, 0, -0.05), (x + step * 0.8, 0, -0.05))]), 2, R(-0.1, 0.06), 0.8); x += step * 0.94
# the core: thin splinters end to end, nearly all light
x = -1.08
while x < 0.98:
    step = min(R(0.2, 0.42), 1.1 - x); y = R(-0.025, 0.025); t = R(0.04, 0.07)
    keep(2, hull([Vector(p) for p in ((x - 0.04, y, -0.02), (x + step * R(0.3, 0.5), y + t, -0.03), (x + step + 0.04, -y, -0.02), (x + step * R(0.5, 0.7), y - t, -0.03), (x + step * 0.5, y, 0.05), (x + step * 0.5, y, -0.08))]),
         1, R(0.1, 0.28), 1.0); x += step * 0.97


# ---- the chunks fly: rigid bodies, baked by stepping, then kept as places for each drawn frame
def simulate(parts, frames, push, spin):
    bpy.ops.rigidbody.world_add(); world = scene.rigidbody_world; world.collection = bpy.data.collections.new("rb"); scene.render.fps = 120
    world.substeps_per_frame = 4; world.solver_iterations = 20; world.point_cache.frame_start = 1; world.point_cache.frame_end = frames * SIM + 10
    scene.gravity = (0, 0, -9)
    # a floor far under them, so nothing falls out of the picture before it has shrunk
    for o in parts:
        world.collection.objects.link(o); b = o.rigid_body; b.collision_shape = "CONVEX_HULL"; b.mass = 0.2; b.friction = 0.3; b.restitution = 0.35
        b.linear_damping = 0.25; b.angular_damping = 0.1; b.use_margin = True; b.collision_margin = 0.002
        # held for three steps while it is carried outwards, then let go with that speed: how Blender throws a body
        h = Vector(o["home"]); away = Vector((h.x * R(0.2, 0.6) + R(-0.3, 0.3), (1 if h.y > 0 else -1) * R(0.6, 1.2) if abs(h.y) > 0.01 else R(-1, 1), R(0.5, 1.3)))
        v = away * push * R(0.7, 1.25); turn = Vector((R(-1, 1), R(-1, 1), R(-1, 1))) * spin
        for f, k in ((1, 0), (4, 3)):
            o.location = h + v * k / 120; o.rotation_euler = turn * k / 120
            o.keyframe_insert("location", frame=f); o.keyframe_insert("rotation_euler", frame=f)
        b.kinematic = True; b.keyframe_insert("kinematic", frame=1); b.keyframe_insert("kinematic", frame=3); b.kinematic = False; b.keyframe_insert("kinematic", frame=4)
    got = {o: [] for o in parts}
    for f in range(1, frames * SIM + 2):
        scene.frame_set(f); dg = bpy.context.evaluated_depsgraph_get()
        if (f - 1) % SIM == 0:
            for o in parts: got[o].append(o.evaluated_get(dg).matrix_world.copy())
    for o in parts:
        o.animation_data_clear(); world.collection.objects.unlink(o)
    bpy.ops.rigidbody.world_remove()
    for o in parts:
        o.location = o["home"]; o.rotation_euler = (0, 0, 0)
    scene.frame_set(1); return got


flights = [simulate(layers[0], 7, 2.6, 7), simulate(layers[1], 7, 3.0, 9), simulate(layers[2], 8, 3.6, 12)]
moved = max((m[-1].translation - Vector(o["home"])).length for o, m in flights[0].items()); print("[icewall] farthest crystal chunk flew %.2f units" % moved)
assert moved > 0.3, "the rigid bodies did not move"

# ---- camera and render
cam = bpy.data.cameras.new("cam"); cam.type = "ORTHO"; cam.ortho_scale = VIEW; co = bpy.data.objects.new("cam", cam); co.location = (0, 0, 6); scene.collection.objects.link(co); scene.camera = co
r = scene.render; r.engine = "CYCLES"; scene.cycles.samples = 24; scene.cycles.use_denoising = False; r.film_transparent = True
r.resolution_x, r.resolution_y = W * 3, H * 3; r.image_settings.file_format = "PNG"; r.image_settings.color_mode = "RGBA"
scene.view_settings.view_transform = "Standard"; scene.display_settings.display_device = "sRGB"


def place(o, m, size, light=None, cracks=None):
    o.hide_render = size <= 0.001
    o.matrix_world = m @ Matrix.Scale(max(size, 0.001), 4)
    o.color = (o["light"] if light is None else light, o["cracks"] if cracks is None else cracks, 0, 1)


def home(o): return Matrix.Translation(Vector(o["home"]))


def back(t): t = min(1, max(0, t)) - 1; return t * t * (2.2 * t + 1.2) + 1    # grows a bit too far and settles


for frame in range(30):
    if frame < GROW:
        t = frame / (GROW - 1)
        for i, parts in enumerate(layers):
            for o in parts:
                h = Vector(o["home"]); k = back((t - (0.42 if i == 0 else 0.16 if i == 1 else 0) - 0.14 * abs(h.x)) / 0.42)
                # crystals push out from the middle line; slabs and core come up
                m = Matrix.Translation(Vector((h.x, h.y * (0.25 + 0.75 * k), h.z - 0.3 * (1 - k))))
                place(o, m, k, o["light"] + 0.35 * (1 - t))
    else:
        for i, parts in enumerate(layers):
            start, count = BREAKS[i]; n = frame - start
            for o in parts:
                if n < 0:                                       # still standing; hurt more with every layer gone, and lit by the blow
                    prev = [b for b in range(i) if frame >= BREAKS[b][0]]
                    lit = max(0, 1 - (frame - BREAKS[prev[-1]][0]) / 4) if prev else 0
                    place(o, home(o), 1, o["light"] + 0.3 * lit, min(1, o["cracks"] + 0.25 * len(prev)))
                elif n >= count - 1 and i < 2: place(o, home(o), 0)
                else:
                    m = flights[i][o][n + 1 if n > 0 else 0]; u = n / (count - 1)
                    place(o, m, 1 if n == 0 else max(0, 1 - 0.95 * u ** 1.5), o["light"] + (0.45 if n == 0 else 0.25 * (1 - u)), 1)
    r.filepath = os.path.join(OUT, "%02d.png" % frame); bpy.ops.render.render(write_still=True)
print("[icewall] done")
