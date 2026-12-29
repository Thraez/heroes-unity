"""The Veil Tyrant's dark curtain (Lab 'curtain'): one column of the board behind cloth cut from his robe, made in Blender.

One unit is 100 px of the game. A curtain is 2.36 wide and 11 long. Frames 0 to 7 it falls open, 8 to 15 it hangs and sways (played there and back),
16 to 23 it tears into strips and drops. curtain_pack.py makes the middle see-through, so a gem's colour still reads.

    "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P curtain_blender.py -- <frames folder>
    python curtain_pack.py <frames folder>
"""
import bpy, math, os, random, sys
OUT = os.path.abspath(sys.argv[sys.argv.index("--") + 1]); os.makedirs(OUT, exist_ok=True)
W, H, NU, NV, TAU, SCALE = 2.36, 11.0, 96, 150, math.tau, 2
CW, CH = 144, 672
bpy.ops.wm.read_factory_settings(use_empty=True); scene = bpy.context.scene


def cloth_mat(name, base, rough, metal, sheen, tint):
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    for k, v in (("Base Color", (*base, 1)), ("Roughness", rough), ("Metallic", metal), ("Sheen Weight", sheen), ("Sheen Tint", (*tint, 1)), ("Sheen Roughness", 0.35)): b.inputs[k].default_value = v
    return m


velvet = cloth_mat("velvet", (0.115, 0.010, 0.042), 0.62, 0, 0.8, (0.95, 0.25, 0.50))
gold = cloth_mat("gold", (0.95, 0.52, 0.13), 0.32, 0.9, 0, (1, 1, 1))
rnd = random.Random(4); strips = [dict(late=rnd.uniform(0, 0.28), turn=rnd.uniform(-0.5, 0.5), side=rnd.uniform(-0.25, 0.25), ph=rnd.uniform(0, TAU)) for _ in range(5)]
cuts = [0, 0.19, 0.42, 0.60, 0.79, 1.0]


def point(u, v, phase, t, strip):
    """Where the cloth is: u across, v down, 0 to 1. phase 'fall', 'hang' or 'tear', t 0 to 1 in it."""
    pleat = 0.13 * math.sin(TAU * 4.5 * u + 0.5 * math.sin(3 * v + 1)) + 0.045 * math.sin(TAU * 9.5 * u + 1.3 + 2 * v)
    x = (u - 0.5) * (W - 0.24); top = H / 2 - 0.12
    if phase == "hang":
        s = math.sin(TAU * t - 3.6 * v); x += 0.05 * v * s; pleat *= 1 + 0.25 * math.sin(TAU * t - 5 * v + 6 * u)
        return x, pleat - 0.06 * v * s, top - v * (H - 0.34)
    if phase == "fall":
        # it drops from the top with its folds still packed together near the hem, runs a little too long and springs back
        k = (0.10, 0.30, 0.58, 0.88, 1.03, 1.02, 0.985, 1.0)[round(t * 7)]; pack = max(0, 1 - k); y = v * k + 0
        y = k * (1 - (1 - v) ** (1 + 1.4 * pack)); wave = 0.22 * pack * math.sin(26 * v + 3 * u)
        x *= 1 - 0.10 * pack * math.sin(math.pi * v); x += 0.10 * (1 - t) * math.sin(5 * v + 8 * t)
        return x, pleat * (1 + 0.6 * pack) + wave, top - y * (H - 0.34)
    # tear: five strips let go one after the other; each folds in on itself and whips aside as it falls
    q = max(0, (t - strip["late"] * 0.55) / (1 - strip["late"] * 0.55)); fall = 15.0 * q * q; crumple = min(0.75, 1.3 * q)
    y = top - fall - v * (H - 0.34) * (1 - crumple * (0.55 + 0.45 * v)); mid = strip["side"] * q * 1.6
    x = x * (1 - 0.22 * q) + 0.45 * mid + 0.22 * q * math.sin(7 * v + strip["ph"] + 9 * q) + 0.5 * strip["turn"] * q * (0.5 - v)
    return x, pleat * (1 - 0.6 * min(1, 2 * q)) + 0.45 * q * math.sin(9 * v + strip["ph"]), y


def build(phase, t):
    for o in list(scene.collection.objects):
        if o.name.startswith("cloth"): bpy.data.objects.remove(o)
    for n in range(5 if phase == "tear" else 1):
        u0, u1 = (cuts[n], cuts[n + 1]) if phase == "tear" else (0, 1); nu = max(8, round(NU * (u1 - u0))); strip = strips[n]; pts, faces, which = [], [], []
        for j in range(NV + 1):
            for i in range(nu + 1):
                v = j / NV; u = u0 + (u1 - u0) * i / nu
                if phase == "tear":   # ragged sides
                    r = 0.010 * math.sin(19 * v + n * 2) + 0.007 * math.sin(53 * v + n); u += r * (1 if i == nu else -1 if i == 0 else 0)
                x, d, y = point(u, v, phase, t, strip); pts.append((x, -d, y))
        for j in range(NV):
            for i in range(nu):
                a = j * (nu + 1) + i; faces.append((a, a + 1, a + nu + 2, a + nu + 1)); u = u0 + (u1 - u0) * (i + 0.5) / nu; v = (j + 0.5) / NV
                braid = u < 0.022 or u > 0.978 or 0.945 < v < 0.957 or v > 0.978 or (0.957 <= v <= 0.978 and math.sin(TAU * 11 * u) > 0.55)
                which.append(1 if braid else 0)
        me = bpy.data.meshes.new("cloth"); me.from_pydata(pts, [], faces); me.materials.append(velvet); me.materials.append(gold)
        me.polygons.foreach_set("material_index", which); me.polygons.foreach_set("use_smooth", [True] * len(faces)); o = bpy.data.objects.new("cloth", me); scene.collection.objects.link(o)


def lamp(kind, at, power, col, size):
    l = bpy.data.lights.new("l", kind); l.energy = power; l.color = col
    if kind == "AREA": l.size = size
    o = bpy.data.objects.new("l", l); o.location = at; scene.collection.objects.link(o); d = bpy.data.objects.new("aim", None); scene.collection.objects.link(d); c = o.constraints.new("TRACK_TO"); c.target = d; c.track_axis = "TRACK_NEGATIVE_Z"; c.up_axis = "UP_Y"


lamp("SUN", (-6, -5, 6), 4.2, (1, 0.80, 0.86), 0); lamp("SUN", (7, -2.5, -1), 1.6, (0.75, 0.35, 1.0), 0)
world = bpy.data.worlds.new("w"); scene.world = world; world.use_nodes = True; world.node_tree.nodes["Background"].inputs[0].default_value = (0.35, 0.18, 0.40, 1); world.node_tree.nodes["Background"].inputs[1].default_value = 0.35
cam = bpy.data.cameras.new("cam"); cam.type = "ORTHO"; cam.ortho_scale = H; cam.sensor_fit = "VERTICAL"; co = bpy.data.objects.new("cam", cam); co.location = (0, -20, 0); co.rotation_euler = (math.pi / 2, 0, 0); scene.collection.objects.link(co); scene.camera = co
r = scene.render; r.engine = "CYCLES"; scene.cycles.samples = 40; scene.cycles.use_denoising = False; r.film_transparent = True; scene.cycles.max_bounces = 3
r.resolution_x, r.resolution_y = CW * SCALE, CH * SCALE; r.image_settings.file_format = "PNG"; r.image_settings.color_mode = "RGBA"; scene.view_settings.view_transform = "Standard"
only = os.environ.get("ONLY")
for i in range(24):
    if only and str(i) not in only.split(","): continue
    build(("fall", "hang", "tear")[i // 8], (i % 8) / 7 if i < 8 else (i % 8) / 8 if i < 16 else (i - 15) / 8)
    r.filepath = os.path.join(OUT, "f%02d.png" % i); bpy.ops.render.render(write_still=True)
