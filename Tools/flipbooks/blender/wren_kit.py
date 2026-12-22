"""What Wren's sheets share: an orthographic scene without lights (every material makes its own light, so the paint colours
come out as written), a painted facet material, tongues that wave in a closed loop, and render plus pack."""
import bpy, math, os, sys
import numpy as np

RAW = os.path.join(os.path.expanduser("~"), "Documents", "heroes-art-raw", "vfx-3")
GAME = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "Assets", "Heroes", "Resources", "VFX")


def lin(c):
    """A painted (sRGB) colour as the renderer wants it."""
    return tuple(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c)


def scene(size, view):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene; r = s.render
    s.render.engine = "BLENDER_EEVEE" if "BLENDER_EEVEE" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE_NEXT"
    s.eevee.taa_render_samples = 16
    r.resolution_x = r.resolution_y = size; r.film_transparent = True
    r.image_settings.file_format = "PNG"; r.image_settings.color_mode = "RGBA"
    s.view_settings.view_transform = "Standard"
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); s.collection.objects.link(cam); s.camera = cam
    cam.data.type = "ORTHO"; cam.data.ortho_scale = view; cam.location = (0, 0, 10)
    return s


def facets(name, stops, light=(-.45, .62, .64), grain=.12):
    """Colour from the way a face looks at the light, in a few painted steps with a little brush noise."""
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N = t.nodes.new; L = t.links.new
    g = N("ShaderNodeNewGeometry"); d = N("ShaderNodeVectorMath"); d.operation = "DOT_PRODUCT"; d.inputs[1].default_value = light; L(g.outputs["Normal"], d.inputs[0])
    co = N("ShaderNodeTexCoord"); n = N("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = 3.5; n.inputs["Detail"].default_value = 5; L(co.outputs["Object"], n.inputs["Vector"])
    a = N("ShaderNodeMath"); a.operation = "MULTIPLY_ADD"; a.inputs[1].default_value = .5; a.inputs[2].default_value = .5 - grain; L(d.outputs["Value"], a.inputs[0])
    b = N("ShaderNodeMath"); b.operation = "MULTIPLY_ADD"; b.inputs[1].default_value = grain * 2; L(n.outputs["Fac"] if "Fac" in n.outputs else n.outputs[0], b.inputs[0]); L(a.outputs[0], b.inputs[2])
    r = N("ShaderNodeValToRGB"); el = r.color_ramp.elements
    while len(el) < len(stops): el.new(.5)
    for e, (p, c) in zip(el, stops): e.position = p; e.color = (*lin(c), 1)
    L(b.outputs[0], r.inputs[0]); e = N("ShaderNodeEmission"); L(r.outputs[0], e.inputs[0]); o = N("ShaderNodeOutputMaterial"); L(e.outputs[0], o.inputs[0])
    return m


def vertex(name, add=False):
    """Colour and see-through from the mesh's own 'col' attribute. add: light on light."""
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N = t.nodes.new; L = t.links.new
    m.surface_render_method = "BLENDED"
    c = N("ShaderNodeVertexColor"); c.layer_name = "col"; e = N("ShaderNodeEmission"); L(c.outputs["Color"], e.inputs[0]); tr = N("ShaderNodeBsdfTransparent"); o = N("ShaderNodeOutputMaterial")
    if add: s = N("ShaderNodeAddShader"); L(c.outputs["Alpha"], e.inputs[1]); L(e.outputs[0], s.inputs[0]); L(tr.outputs[0], s.inputs[1])
    else: s = N("ShaderNodeMixShader"); L(c.outputs["Alpha"], s.inputs[0]); L(tr.outputs[0], s.inputs[1]); L(e.outputs[0], s.inputs[2])
    L(s.outputs[0], o.inputs[0]); return m


def mesh(name, mat, z=0.0):
    me = bpy.data.meshes.new(name); ob = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(ob); me.materials.append(mat); ob.location.z = z; return ob


def fill(ob, verts, faces, cols):
    """New shape for a mesh made by mesh(): verts n x 2, cols n x 4 (straight alpha)."""
    me = ob.data; me.clear_geometry(); v = np.zeros((len(verts), 3)); v[:, :2] = verts
    me.from_pydata(v.tolist(), [], faces)
    a = me.color_attributes.new("col", "FLOAT_COLOR", "POINT"); a.data.foreach_set("color", np.asarray(cols, dtype=np.float32).ravel()); me.update()


def ribbon(spine, width, cols, base):
    """A strip along spine (n x 2) with soft sides: five points across, the outer ones clear. Returns verts, faces, cols."""
    n = len(spine); d = np.gradient(spine, axis=0); d /= np.maximum(1e-6, np.linalg.norm(d, axis=1))[:, None]; side = np.stack([-d[:, 1], d[:, 0]], 1)
    k = np.array([-1, -.5, 0, .5, 1]); a = np.array([0, .7, 1, .7, 0])
    v = (spine[:, None] + side[:, None] * (np.asarray(width)[:, None] * k[None])[..., None]).reshape(-1, 2)
    c = np.repeat(np.asarray(cols)[:, None], 5, 1); c[..., 3] *= a[None]; f = []
    for i in range(n - 1):
        for j in range(4): q = base + i * 5 + j; f.append((q, q + 1, q + 6, q + 5))
    return v, f, c.reshape(-1, 4)


def disc(name, r, col, z):
    ob = mesh(name, vertex(name), z); n = 48; col = lin(col); vs, cs = [(0, 0)], [(*col, 1)]; f = []
    for ring, (rr, a) in enumerate([(.25, .75), (.5, .35), (.75, .1), (1, 0)]):
        for i in range(n): w = 2 * math.pi * i / n; vs.append((r * rr * math.cos(w), r * rr * math.sin(w))); cs.append((*col, a))
        for i in range(n):
            j = (i + 1) % n; o = 1 + ring * n
            f.append((0, 1 + i, 1 + j) if ring == 0 else (o - n + i, o + i, o + j, o - n + j))
    ob["cols"] = 1; fill(ob, vs, f, cs); ob["a"] = [c[3] for c in cs]; return ob


def glow(ob, size, a):
    ob.scale = (size, size, 1); at = ob.data.color_attributes["col"].data
    for d, k in zip(at, ob["a"]): c = d.color; d.color = (c[0], c[1], c[2], k * a)


def render(name, frames, cols, cell, pose, alpha, keep=None):
    bpy.context.scene.render.film_transparent = alpha; raw = os.path.join(RAW, name); os.makedirs(raw, exist_ok=True); sc = bpy.context.scene; size = sc.render.resolution_x; rows = -(-frames // cols); shots = []
    for f in range(frames):
        pose(f); sc.render.filepath = os.path.join(raw, "%02d.png" % f); bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(sc.render.filepath, check_existing=False); im.colorspace_settings.name = "Non-Color"; im.alpha_mode = "CHANNEL_PACKED"
        a = np.array(im.pixels[:], dtype=np.float32).reshape(size, size, 4)[::-1]; bpy.data.images.remove(im)
        k = size // cell; pre = a.copy(); pre[..., :3] *= a[..., 3:]; pre = pre.reshape(cell, k, cell, k, 4).mean((1, 3))      # scaled down with the alpha multiplied in, so no dark edge
        if keep is not None: pre = keep(pre)
        shots.append(pre)
    out = np.zeros((rows * cell, cols * cell, 4), np.float32)
    for f, a in enumerate(shots): y, x = divmod(f, cols); out[y * cell:(y + 1) * cell, x * cell:(x + 1) * cell] = a
    if alpha: out[..., :3] = np.where(out[..., 3:] > .004, out[..., :3] / np.maximum(out[..., 3:], .004), 0)
    else: out[..., 3] = 1
    path = os.path.join(GAME, "flip-%s.png" % name); im = bpy.data.images.new(name, cols * cell, rows * cell, alpha=True); im.colorspace_settings.name = "Non-Color"; im.alpha_mode = "CHANNEL_PACKED"
    im.pixels.foreach_set(np.clip(out[::-1], 0, 1).ravel()); im.filepath_raw = path; im.file_format = "PNG"; im.save()
    print("flip-%s %d x %d, %.2f MB" % (name, cols * cell, rows * cell, cols * cell * rows * cell / 1048576))
