"""flip-dusk-shatter: a Dusk gem cracks, lights up along the cracks and flies apart (Wren's Eclipse, ShatterSig.Break).

    blender -b --python dusk_shatter.py                     renders and packs

The gem has the board gem's own outline (BoardLookGems, colour 4), is cut into real pieces by planes half way between
random points, and each piece flies on its own path with its own spin. Straight alpha, 12 frames, 4 x 3 cells of 192.
Raw frames: Documents/heroes-art-raw/vfx-3/dusk-shatter."""
import bpy, bmesh, math, os, random, sys
from mathutils import Vector, Euler, Matrix
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import wren_kit as kit

FRAMES, CELL, VIEW = 12, 192, 4.0     # VIEW: gem units across a cell; the gem is 1.84 tall
R = random.Random(12)
OUT = [(0, .92), (-.72, .30), (-.52, -.42), (0, -.92), (.52, -.42), (.72, .30)]

def gem():
    bm = bmesh.new()
    rim = [bm.verts.new((x, y, 0)) for x, y in OUT]; top = [bm.verts.new((x * .45, .05 + (y - .05) * .45, .34)) for x, y in OUT]; low = bm.verts.new((0, 0, -.45))
    bm.faces.new(top)
    for i in range(6):
        j = (i + 1) % 6
        bm.faces.new((rim[i], rim[j], top[j], top[i])); bm.faces.new((rim[j], rim[i], low))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

def pieces():
    seeds = []
    while len(seeds) < 17:
        p = Vector((R.uniform(-.7, .7), R.uniform(-.9, .9), R.uniform(-.2, .25)))
        if abs(p.x) / .75 + abs(p.y) / 1.25 < 1 and all((p - q).length > .25 for q in seeds): seeds.append(p)
    whole = gem()
    for s in seeds:
        bm = whole.copy()
        lay = bm.faces.layers.int.new("cut")
        for q in seeds:
            if q is s: continue
            n = q - s
            r = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(s + q) / 2, plane_no=n, clear_outer=True)
            edges = [e for e in r["geom_cut"] if isinstance(e, bmesh.types.BMEdge)]
            if edges:
                for f in bmesh.ops.edgeloop_fill(bm, edges=edges)["faces"]: f[lay] = 1
        if len(bm.faces) < 4: continue
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        mid = sum((v.co for v in bm.verts), Vector()) / len(bm.verts)
        bmesh.ops.translate(bm, verts=bm.verts, vec=-mid)
        me = bpy.data.meshes.new("bit"); 
        for f in bm.faces: f.material_index = f[lay]
        bm.to_mesh(me); ob = bpy.data.objects.new("bit", me); bpy.context.collection.objects.link(ob)
        yield ob, mid

kit.scene(CELL * 2, VIEW)
skin = kit.facets("skin", [(0, (.13, .05, .24)), (.45, (.3, .13, .52)), (.75, (.52, .3, .8)), (1, (.86, .72, 1))])
cut = kit.facets("cut", [(0, (.36, .12, .72)), (.5, (.66, .36, .98)), (1, (.98, .88, 1))])
bits = []
for ob, mid in pieces():
    ob.data.materials.append(skin); ob.data.materials.append(cut)
    out = Vector((mid.x, mid.y, 0)); out = out.normalized() if out.length > .02 else Vector((R.uniform(-1, 1), 1, 0)).normalized()
    v = out * R.choice([1.4, 3, 4.2, 5.5, 6.5]) * R.uniform(.85, 1.1) + Vector((R.uniform(-.5, .5), R.uniform(.2, 1.3), 0))
    bits.append((ob, mid, v, Vector([R.uniform(-9, 9) for _ in range(3)]), R.uniform(.8, 1)))
# small chips off the cracks
for i in range(16):
    bm = bmesh.new(); bmesh.ops.create_cone(bm, segments=3, radius1=.05, radius2=0, depth=R.uniform(.12, .26), cap_ends=True)
    me = bpy.data.meshes.new("chip"); bm.to_mesh(me); ob = bpy.data.objects.new("chip", me); bpy.context.collection.objects.link(ob); me.materials.append(cut)
    a = R.uniform(0, 2 * math.pi); d = Vector((math.cos(a), math.sin(a), 0))
    bits.append((ob, d * R.uniform(.1, .5) + Vector((0, 0, .5)), d * R.uniform(3.5, 9) + Vector((0, .6, 0)), Vector([R.uniform(-14, 14) for _ in range(3)]), 0))
glow = kit.disc("glow", 1.0, (.78, .5, 1), -1.5)

def pose(f):
    t = max(0, f - 1.0) / 24                          # the burst starts after frame 1
    for ob, mid, v, spin, whole in bits:
        drag = (1 - math.exp(-3.2 * t)) / 3.2          # fast out, then it hangs and falls
        ob.location = mid * (1 + (.05 if f == 1 else 0)) + v * drag + Vector((0, -3 * t * t, 0))
        ob.rotation_euler = Euler(spin * drag)
        k = 1 - max(0, (t - .2) / .27) ** 1.4 if t > .2 else 1
        s = (.93 if f <= 1 else 1) * max(.001, k)
        ob.scale = (s,) * 3 if whole or f >= 1 else (.001,) * 3
    g = [.9, 1.45, 1.75, 1.2, .6][f] if f < 5 else 0
    kit.glow(glow, max(.001, g), [.75, 1, .8, .4, .15][f] if f < 5 else 0)

kit.render("dusk-shatter", FRAMES, 4, CELL, pose, alpha=True)
