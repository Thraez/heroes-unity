"""Sola's ribbons of light: flip-sun-step (a twirl that opens and lets go) and flip-sun-orbit (a loop round her light copy).

blender -b --factory-startup --python Tools/flipbooks/blender/sun_ribbons.py -- sun-step|sun-orbit [more frames a tick]
then: python Tools/flipbooks/blender/sun_ribbons_pack.py

The ribbons are real cloth: long strips whose head is swung round on a path while the cloth solver whips the rest after it. They are drawn as light silk (additive, bright at the edges and where it folds). Red holds the gold
ribbon, green the coral one, blue the sparks; the pack script gives them their colours. Raw frames go outside the repo.
"""
import bpy, sys, os, math, random, struct
from math import sin, cos, pi, tau
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
NAME = args[0]; SUB = int(args[1]) if len(args) > 1 else 3
OUT = os.path.join("C:/Users/pvpro/Documents/heroes-art-raw/vfx-3", NAME); os.makedirs(OUT, exist_ok=True)
for f in os.listdir(OUT):
    if f.startswith("raw-"): os.remove(os.path.join(OUT, f))
STEP = NAME == "sun-step"
random.seed(7)

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.render.engine = "BLENDER_EEVEE"
sc.eevee.taa_render_samples = 16
sc.render.film_transparent = False
sc.view_settings.view_transform = "Raw"
sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGB"; sc.render.image_settings.color_depth = "16"
sc.render.resolution_x, sc.render.resolution_y = (440, 440) if STEP else (416, 208)
sc.world = bpy.data.worlds.new("Black"); sc.world.use_nodes = True
for n in sc.world.node_tree.nodes:
    if n.type == "BACKGROUND": n.inputs[0].default_value = (0, 0, 0, 1); n.inputs[1].default_value = 0

cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = "ORTHO"; cam.data.ortho_scale = 2.9 if STEP else 2.75
tilt = math.radians(24 if STEP else 20)          # seen a little from above, so a turn reads as a ring round somebody
cam.location = (0, -8 * cos(tilt), 8 * sin(tilt) + (0.62 if STEP else 0.0)); cam.rotation_euler = (pi / 2 - tilt, 0, 0)

def smooth(a, b, x):
    x = min(1, max(0, (x - a) / (b - a))); return x * x * (3 - 2 * x)

def silk(name, channel, strength):
    """Light, not cloth: it adds up, its two edges and its folds are bright, fine threads run along it, and it thins to the tail."""
    m = bpy.data.materials.new(name); m.use_nodes = True; m.surface_render_method = "BLENDED"; m.use_backface_culling = False
    t = m.node_tree; N = t.nodes; N.clear(); L = t.links.new
    def math_(op, a, b=None, clamp=False):
        n = N.new("ShaderNodeMath"); n.operation = op; n.use_clamp = clamp
        for i, x in enumerate((a, b)):
            if x is None: continue
            if isinstance(x, (int, float)): n.inputs[i].default_value = x
            else: L(x, n.inputs[i])
        return n.outputs[0]
    uv = N.new("ShaderNodeUVMap"); sep = N.new("ShaderNodeSeparateXYZ"); L(uv.outputs[0], sep.inputs[0]); u, v = sep.outputs[0], sep.outputs[1]
    across = math_("ABSOLUTE", math_("SUBTRACT", math_("MULTIPLY", v, 2.0), 1.0))
    edge = math_("POWER", across, 7.0)
    wave = N.new("ShaderNodeTexNoise"); wave.inputs["Scale"].default_value = 1.0; wave.inputs["Detail"].default_value = 3
    comb = N.new("ShaderNodeCombineXYZ"); L(math_("MULTIPLY", u, 5.0), comb.inputs[0]); L(math_("MULTIPLY", v, 13.0), comb.inputs[1]); L(comb.outputs[0], wave.inputs["Vector"])
    threads = math_("POWER", wave.outputs[0], 2.6)
    lw = N.new("ShaderNodeLayerWeight"); lw.inputs[0].default_value = 0.35
    fold = math_("POWER", lw.outputs["Facing"], 2.0)
    soft = math_("SUBTRACT", 1.0, math_("POWER", across, 18.0))
    body = math_("ADD", math_("ADD", math_("MULTIPLY", threads, 1.5), math_("MULTIPLY", edge, 0.55)), math_("MULTIPLY", fold, 0.5))
    tail = math_("POWER", math_("SUBTRACT", 1.0, u, True), 0.9)
    head = math_("MULTIPLY", u, 22.0, True)
    a = math_("MULTIPLY", math_("MULTIPLY", math_("MULTIPLY", body, soft), math_("MULTIPLY", tail, head)), strength)
    em = N.new("ShaderNodeEmission"); em.inputs[0].default_value = tuple(1.0 if i == channel else 0.0 for i in range(3)) + (1,)
    L(a, em.inputs[1])
    tr = N.new("ShaderNodeBsdfTransparent"); add = N.new("ShaderNodeAddShader"); L(em.outputs[0], add.inputs[0]); L(tr.outputs[0], add.inputs[1])
    out = N.new("ShaderNodeOutputMaterial"); L(add.outputs[0], out.inputs[0])
    return m

def ribbon(name, channel, lag, width, path, strength, hold, along=110, across=6):
    """A strip that is drawn after its own head: the row at u is asked to be where the head was u * lag ticks ago (a point cache
    file moves it), and is held to that place the less the nearer it is to the tail (hold: head, tail). The cloth solver does the rest."""
    faces, uvs = [], []; k = across + 1
    for i in range(along + 1):
        for j in range(k): uvs.append((i / along, j / across))
    for i in range(along):
        for j in range(across): faces.append((i * k + j, i * k + j + 1, (i + 1) * k + j + 1, (i + 1) * k + j))
    def shape(t):
        out = []
        for i in range(along + 1):
            u = i / along; q, a, r = path(t - u * lag); up = Vector((0, 0, 1)) * cos(r) + Vector((-sin(a), cos(a), 0)) * sin(r)
            w = width * (0.3 + 0.7 * min(1, u * 6)) * (1 - 0.78 * u ** 1.7) * WIDE(t - u * lag)
            for j in range(k): out.append(q + up * ((j / across - 0.5) * w))
        return out
    me = bpy.data.meshes.new(name); me.from_pydata(shape(0), [], faces); me.update()
    lay = me.uv_layers.new(name="UVMap")
    for loop in me.loops: lay.data[loop.index].uv = uvs[loop.vertex_index]
    for p in me.polygons: p.use_smooth = True
    ob = bpy.data.objects.new(name, me); sc.collection.objects.link(ob); me.materials.append(silk(name, channel, strength))
    pc = os.path.join(OUT, name + ".pc2")
    with open(pc, "wb") as f:
        n = len(me.vertices); f.write(struct.pack("<12siiffi", b"POINTCACHE2\0", 1, n, 0.0, 1.0, LAST + 3))
        for t in range(LAST + 3):
            for v in shape(t): f.write(struct.pack("<fff", *v))
    m = ob.modifiers.new("Path", "MESH_CACHE"); m.cache_format = "PC2"; m.filepath = pc; m.frame_start = 0
    m.forward_axis = "POS_Y"; m.up_axis = "POS_Z"
    g = ob.vertex_groups.new(name="hold")
    for i in range(along + 1):
        u = i / along; g.add(list(range(i * k, i * k + k)), 1.0 if i < 3 else hold[0] + (hold[1] - hold[0]) * u ** 0.6, "REPLACE")
    c = ob.modifiers.new("Silk", "CLOTH"); s = c.settings
    s.quality = 8; s.mass = 0.05; s.air_damping = 0.9; s.tension_stiffness = 14; s.compression_stiffness = 3; s.shear_stiffness = 3; s.bending_stiffness = 0.03
    s.vertex_group_mass = "hold"; s.pin_stiffness = 0.6; s.use_dynamic_mesh = True; s.effector_weights.gravity = GRAVITY
    c.collision_settings.use_collision = False
    c.point_cache.frame_start = 1; c.point_cache.frame_end = LAST
    b = ob.modifiers.new("Smooth", "SUBSURF"); b.levels = b.render_levels = 1
    return ob

if STEP:
    TICKS = 16; EVERY = 2; LAST = 9 + TICKS * EVERY; GRAVITY = -0.1
    WIDE = lambda t: 0.25 + 0.75 * smooth(0, 7, t)
    def swing(phase, r1, rise, roll):
        def path(t):
            q = max(0, t - 1) / 30; e = 1 - max(0, 1 - q) ** 2.0
            a = phase + 1.9 * tau * (1 - max(0, 1 - q) ** 1.7) + 0.9 * max(0, q - 1)
            r = 0.05 + r1 * e; z = 0.02 + rise * e ** 1.5 + 0.05 * sin(2 * a)
            return Vector((r * cos(a), r * sin(a), z)), a + pi / 2, roll + 0.35 * sin(a)
        return path
    ribs = [ribbon("gold", 0, 13, 0.40, swing(0.4, 1.02, 0.95, 0.35), 1.25, (.7, .12)), ribbon("coral", 1, 11, 0.30, swing(0.4 + pi, 0.86, 1.25, -0.3), 1.25, (.7, .12)),
            ribbon("gold2", 0, 8, 0.12, swing(2.2, 1.18, 0.55, 0.1), 1.5, (.7, .1))]
else:
    TURN = 48; TICKS = 16; EVERY = 3; LAST = TURN * 4 + 2; GRAVITY = 0.0
    WIDE = lambda t: 1
    def round_(phase, r, z, roll, bob):
        def path(t):
            a = phase + tau * t / TURN
            return Vector((r * cos(a), r * sin(a), z + bob * sin(a + 0.6))), a + pi / 2, roll + 0.3 * sin(a)
        return path
    ribs = [ribbon("gold", 0, 26, 0.30, round_(0, 1.12, 0.0, 0.25, 0.12), 1.35, (.7, .15)), ribbon("coral", 1, 19, 0.20, round_(pi, 1.05, 0.03, -0.25, -0.10), 1.35, (.7, .15))]

wind = bpy.data.objects.new("Air", None); sc.collection.objects.link(wind)
bpy.context.view_layer.objects.active = wind; wind.select_set(True)
bpy.ops.object.forcefield_toggle(); wind.field.type = "TURBULENCE"; wind.field.strength = 2.2 if STEP else 0.15; wind.field.size = 0.7; wind.field.flow = 0.2

# sparks: small beads the ribbons shed, thrown along the turn, slowing as they rise
sparks = []
if STEP:
    m = bpy.data.materials.new("spark"); m.use_nodes = True; t = m.node_tree; t.nodes.clear()
    em = t.nodes.new("ShaderNodeEmission"); em.inputs[0].default_value = (0, 0, 1, 1); em.inputs[1].default_value = 1; o = t.nodes.new("ShaderNodeOutputMaterial"); t.links.new(em.outputs[0], o.inputs[0])
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1); ball = bpy.context.object.data; ball.materials.append(m); bpy.data.objects.remove(bpy.context.object)
    for i in range(44):
        ob = bpy.data.objects.new("spark%d" % i, ball); sc.collection.objects.link(ob)
        born = random.uniform(1, 17); q = (born - 1) / 30; e = 1 - (1 - q) ** 2.0
        a = 0.4 + 1.9 * tau * (1 - (1 - q) ** 1.7) + random.choice((0, pi)) + random.uniform(-.4, .2); r = 0.12 + 0.95 * e
        p = Vector((r * cos(a), r * sin(a), 1.05 * e ** 1.5 + random.uniform(-.1, .1)))
        v = Vector((-sin(a), cos(a), 0)) * random.uniform(.02, .075) + Vector((cos(a), sin(a), 0)) * random.uniform(.01, .05) + Vector((0, 0, random.uniform(.0, .04)))
        sparks.append((ob, born, random.uniform(9, 17), p, v, random.uniform(.010, .024)))

def dress(f):
    for ob, born, life, p, v, size in sparks:
        k = (f - born) / life; on = 0 <= k < 1; ob.hide_render = not on
        if on:
            d = f - born; ob.location = p + v * (1 - 0.93 ** d) / 0.07; s = size * (1 - k) ** 0.7
            ob.scale = (s, s, s)

first = 6 if STEP else TURN * 3
for ob in ribs: ob.modifiers["Silk"].point_cache.use_disk_cache = False
bpy.ops.ptcache.bake_all(bake=True)
n = 0
for t in range(TICKS):
    for s in range(SUB):
        f = first + (t + 0.8 * s / SUB) * EVERY
        sc.frame_set(int(f), subframe=f - int(f)); dress(f)
        # the light goes out of the ribbons from the tail as they let go
        sc.render.filepath = os.path.join(OUT, "raw-%02d-%d.png" % (t, s)); bpy.ops.render.render(write_still=True); n += 1
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, NAME + ".blend"))
print("DONE", NAME, n, "frames")
