"""The three simulations behind the fusion sheets, run inside Blender 5.3 (fuse_pack.py turns what they write into sheets):

    blender -b -P fuse_sim.py -- out-folder [cross] [rain] [wave]

cross  liquid with no gravity: a wall of uneven pieces thrown to the right at different speeds, so it tears. One arm of the cross.
rain   particles: a fountain thrown up from the pair, pulled down by gravity and stirred by the air.
wave   liquid: a ring of water thrown outward over a wet floor. Seen from above it is one wave that rolls to every side.
"""
import math, os, random, shutil, sys
import bpy
import numpy as np

ARGS = sys.argv[sys.argv.index("--") + 1:]
OUT = os.path.abspath(ARGS[0]); WANT = ARGS[1:] or ["cross", "rain", "wave"]
os.makedirs(OUT, exist_ok=True)


def clean(frames):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene; s.frame_start = 1; s.frame_end = frames; s.render.fps = 30; return s


def box(name, at, size):
    bpy.ops.mesh.primitive_cube_add(size=1, location=at); o = bpy.context.object; o.name = name; o.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True); return o


def domain(at, size, kind, res, frames, name):
    o = box("Domain", at, size); bpy.ops.object.modifier_add(type="FLUID"); m = o.modifiers[-1]; m.fluid_type = "DOMAIN"; d = m.domain_settings
    d.domain_type = kind; d.resolution_max = res; d.use_adaptive_domain = False if kind == "GAS" else d.use_adaptive_domain
    cache = os.path.join(OUT, "cache-" + name); shutil.rmtree(cache, ignore_errors=True)
    d.cache_directory = cache; d.cache_type = "ALL"; d.cache_frame_start = 1; d.cache_frame_end = frames
    return o, d


def bake(o):
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    print("bake", bpy.ops.fluid.bake_all())


def flow(o, kind):
    bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_add(type="FLUID"); m = o.modifiers[-1]; m.fluid_type = "FLOW"; f = m.flow_settings
    f.flow_type = kind; return f


def liquid(o, speed=None, out=0.0):
    f = flow(o, "LIQUID"); f.flow_behavior = "GEOMETRY"; f.use_initial_velocity = True
    if speed: f.velocity_coord = speed
    f.velocity_normal = out


def drops(s, dom, frames, name):
    """Where every bit of the liquid is and how fast it goes, frame by frame."""
    keep = {}
    for k in range(1, frames + 1):
        s.frame_set(k); e = dom.evaluated_get(bpy.context.evaluated_depsgraph_get()); ps = e.particle_systems[0]; n = len(ps.particles)
        p = np.zeros(n * 3, np.float32); v = np.zeros(n * 3, np.float32); ps.particles.foreach_get("location", p); ps.particles.foreach_get("velocity", v)
        p, v = p.reshape(-1, 3), v.reshape(-1, 3); keep[f"p{k}"] = p; keep[f"v{k}"] = v; print(k, n, p.min(0) if n else "", p.max(0) if n else "")
    np.savez_compressed(os.path.join(OUT, name + ".npz"), **keep)


def cross(frames=20):
    s = clean(frames); random.seed(5); s.gravity = (0, 0, 0)
    # 10 long, 6 wide (three cells of the board are 6 of its 10), thin: the picture is flat
    dom, d = domain((5.5, 0, 0), (12, 7.6, .9), "LIQUID", 240, frames, "cross")
    d.time_scale = .62; d.particle_number = 4; d.flip_ratio = .99; d.use_flip_particles = False; d.use_flip_particles = True
    for side in ("front", "back", "left", "right", "top", "bottom"): setattr(d, "use_collision_border_" + side, False)
    # a wall of light made of uneven pieces, each with its own speed: the fast ones tear away from the slow ones
    for x, wide, fast in ((.15, .5, 7), (.65, .5, 17), (1.15, .45, 28)):
        y = -1.7
        while y < 1.7:
            w = random.uniform(.16, .5); m = y + w / 2; v = fast * random.uniform(.72, 1.35) * (1.08 - .16 * abs(m))
            liquid(box("Bit", (x + random.uniform(-.06, .06), m, random.uniform(-.03, .03)), (wide * 1.05, w * 1.02, random.uniform(.5, .8))), (v, m * (3.2 + v * .13) + random.uniform(-1.6, 1.6), random.uniform(-.5, .5)))
            y += w
    bpy.ops.object.effector_add(type="TURBULENCE", location=(5, 0, 0)); t = bpy.context.object.field; t.strength = 15; t.size = .9; t.noise = 1
    bake(dom); drops(s, dom, frames, "cross")


def wave(frames=22):
    s = clean(frames); random.seed(3); s.gravity = (0, 0, -30)
    dom, d = domain((0, 0, 1.0), (12, 12, 2.0), "LIQUID", 200, frames, "wave")
    d.particle_number = 2; d.flip_ratio = .97; d.use_flip_particles = False; d.use_flip_particles = True
    for side in ("front", "back", "left", "right", "top"): setattr(d, "use_collision_border_" + side, False)
    d.time_scale = .85
    # still water on the whole floor for the wave to climb on, and a ring of uneven pieces thrown outward through it
    liquid(box("Floor", (0, 0, .09), (11.6, 11.6, .18)), (0, 0, 0)); N = 26
    for i in range(N):
        a = i * 2 * math.pi / N + random.uniform(-.06, .06); r = random.uniform(.78, 1.0); v = 15 * random.uniform(.78, 1.22)
        o = box("Bit", (r * math.cos(a), r * math.sin(a), .62), (random.uniform(.5, .75), 2 * math.pi * r / N * 1.25, random.uniform(.8, 1.15))); o.rotation_euler[2] = a
        liquid(o, (v * math.cos(a), v * math.sin(a), random.uniform(1, 4)))
    bake(dom); drops(s, dom, frames, "wave")


def rain(frames=30):
    s = clean(frames); s.gravity = (0, 0, -46)
    bpy.ops.mesh.primitive_uv_sphere_add(radius=.18, location=(0, 0, 0)); o = bpy.context.object
    keep = {}
    for i, (count, up, side, size) in enumerate(((150, 15.5, .30, .5), (110, 12.0, .42, 1.0), (60, 18.5, .16, .7))):
        bpy.ops.object.particle_system_add(); ps = o.particle_systems[-1]; ps.seed = 11 + i; p = ps.settings
        p.count = count; p.frame_start = 1; p.frame_end = 4; p.lifetime = 40; p.lifetime_random = .3; p.emit_from = "VOLUME"; p.physics_type = "NEWTON"
        p.normal_factor = up * side; p.object_align_factor = (0, 0, up); p.factor_random = up * .22; p.drag_factor = .02; p.particle_size = size * .1; p.size_random = .6
    bpy.ops.object.effector_add(type="TURBULENCE", location=(0, 0, 0)); t = bpy.context.object.field; t.strength = 14; t.size = 1.4; t.noise = 1
    bpy.context.view_layer.update()
    for k in range(1, frames + 1):
        s.frame_set(k); e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); L = []
        for i, ps in enumerate(e.particle_systems):
            n = len(ps.particles); g = lambda q, w, t=np.float32: (lambda a: (ps.particles.foreach_get(q, a), a)[1])(np.zeros(n * w, t)).reshape(n, w)
            alive = np.array([[1.0 if x.alive_state == "ALIVE" else 0.0] for x in ps.particles], np.float32)
            L.append(np.concatenate([g("location", 3), g("velocity", 3), g("size", 1), alive, np.full((n, 1), i, np.float32)], 1))
        keep[f"p{k}"] = np.concatenate(L); a = keep[f"p{k}"]; print(k, int(a[:, 7].sum()), a[a[:, 7] > 0][:, :3].max(0) if a[:, 7].any() else "")
    np.savez_compressed(os.path.join(OUT, "rain.npz"), **keep)


for w in WANT: {"cross": cross, "rain": rain, "wave": wave}[w]()
