"""Character kit for the Albanian card-table avatars (run inside Blender).

One clean, smooth, stylized body type shared by every character:
  rounded torso loft, slim tube legs, chunky rounded shoes, separate arm pieces whose origins
  sit on the game's shoulder/elbow pivots (see AvatarView.cs), and a simple friendly head.

Usage in Blender:  exec(open(r"...\\charkit.py").read());  build("Plis_Man");  export("Plis_Man")

Coordinates: helpers take Unity avatar space (x right, y up, z towards the table, floor at 0)
and convert with U(). Blender +X = Unity -X, Blender -Y = Unity +Z.
"""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

ROOT = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else r"c:\Users\Nart\Demo 2.0\Art\Characters"
FBX_DIR = r"c:\Users\Nart\Demo 2.0\Assets\Resources\Characters"

# Game contract (AvatarView.cs): arm pivots and the resting pose used for previews
SHOULDER_X, SHOULDER_Y, SHOULDER_Z = 0.29, 1.24, 0.02
ELBOW_DROP, HAND_DROP = 0.34, 0.38
REST_UPPER, REST_FORE, REST_YAW = -40.0, -95.0, 14.0
HEAD_POS, HEAD_SCALE = (0.0, 1.595, 0.02), 1.14
NECK_PIVOT_Y = 1.43        # the head turns and nods about this point (just under the chin)

CUR = {"coll": "Plis_Man"}      # collection that new objects go into


# ---------------------------------------------------------------- basics
def U(x, y, z):
    return Vector((-x, -z, y))

def coll(name=None):
    name = name or CUR["coll"]
    c = bpy.data.collections.get(name)
    if not c:
        c = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(c)
    return c

def mat(name, col, rough=0.5, metal=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*col, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    m.diffuse_color = (*col, 1)
    return m

def materials():
    """Material names are the contract with Unity: AvatarView recolours them per player."""
    mat('Skin', (0.80, 0.56, 0.42), 0.5); mat('Lip', (0.62, 0.30, 0.27), 0.4)
    mat('Hair', (0.05, 0.035, 0.025), 0.55); mat('EyeWhite', (0.95, 0.95, 0.95), 0.1)
    mat('Pupil', (0.02, 0.02, 0.025), 0.05); mat('Shirt', (0.90, 0.88, 0.82), 0.85)
    mat('Vest', (0.03, 0.03, 0.035), 0.75); mat('Gold', (0.85, 0.62, 0.22), 0.35, 0.9)
    mat('Belt', (0.55, 0.04, 0.05), 0.8); mat('Wool', (0.86, 0.84, 0.78), 0.95)
    mat('Braid', (0.02, 0.02, 0.025), 0.8); mat('Leather', (0.24, 0.13, 0.07), 0.6)
    mat('Felt', (0.93, 0.92, 0.88), 0.98); mat('Skirt', (0.07, 0.06, 0.08), 0.9)
    mat('Apron', (0.60, 0.06, 0.07), 0.85)

def M(name):
    return bpy.data.materials[name]

def base_name(o_or_name):
    n = o_or_name if isinstance(o_or_name, str) else o_or_name.name
    return n.split(".")[0]

def find_here(name):
    """An object with this base name in the current character's collection (names repeat across characters)."""
    return next((x for x in coll().all_objects if base_name(x) == name), None)

def new_obj(name, data):
    o = find_here(name)
    if o:
        bpy.data.objects.remove(o, do_unlink=True)
    o = bpy.data.objects.new(name, data)
    coll().objects.link(o)
    return o

def smooth_shade(o):
    for p in o.data.polygons:
        p.use_smooth = True

def add_mat(o, m):
    names = [s.name for s in o.data.materials if s]
    if m.name not in names:
        o.data.materials.append(m)
    return [s.name for s in o.data.materials].index(m.name)

def pieces(bm):
    """The connected pieces of a bmesh, as lists of faces."""
    bm.faces.ensure_lookup_table(); bm.faces.index_update()
    seen = set()
    for f in bm.faces:
        if f.index in seen: continue
        stack, comp = [f], []; seen.add(f.index)
        while stack:
            g = stack.pop(); comp.append(g)
            for e in g.edges:
                for k in e.link_faces:
                    if k.index not in seen: seen.add(k.index); stack.append(k)
        yield comp

def outwardness(comp):
    c = sum((g.calc_center_median() for g in comp), Vector()) / len(comp)
    return sum((g.calc_center_median() - c).dot(g.normal) * g.calc_area() for g in comp)

def face_out(bm):
    """Consistent outward normals, for open shells too. Unity hides back faces, Blender does not, so this matters."""
    bm.normal_update()
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    for comp in list(pieces(bm)):
        if outwardness(comp) < 0:
            bmesh.ops.reverse_faces(bm, faces=comp)

def mesh_obj(name, bm, matname):
    face_out(bm)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = new_obj(name, me); o.data.materials.append(M(matname)); smooth_shade(o)
    return o

def tris(o):
    return sum(len(p.vertices) - 2 for p in o.data.polygons)


# ---------------------------------------------------------------- shape helpers
def meta_mesh(name, elems, res=0.003, matname='Skin'):
    """elems: ('cap', a, b, r) or ('ell', c, (sx, sy, sz)) in Blender coords -> one smooth mesh."""
    mb = bpy.data.metaballs.new(name + "_mb"); mb.resolution = res; mb.threshold = 0.6
    mo = bpy.data.objects.new(name + "_mb", mb); coll().objects.link(mo)
    for el in elems:
        if el[0] == 'cap':
            _, a, b, r = el; a, b = Vector(a), Vector(b)
            e = mb.elements.new(type='CAPSULE'); e.co = (a + b) / 2; e.radius = r * 1.7
            e.size_x = max(1e-4, (b - a).length / 2)
            d = (b - a).normalized() if (b - a).length > 1e-6 else Vector((1, 0, 0))
            e.rotation = Vector((1, 0, 0)).rotation_difference(d)
        else:
            _, c, s = el
            e = mb.elements.new(type='ELLIPSOID'); e.co = Vector(c); e.radius = 1.0
            e.size_x, e.size_y, e.size_z = s[0] * 1.7, s[1] * 1.7, s[2] * 1.7
    me = bpy.data.meshes.new_from_object(mo.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(mo, do_unlink=True); bpy.data.metaballs.remove(mb)
    o = new_obj(name, me); o.data.materials.append(M(matname)); smooth_shade(o)
    return o

def shell(name, src, keep, offset, matname):
    """Copy of src's faces where keep(center, normal), pushed out along normals (src local space)."""
    bm = bmesh.new(); bm.from_mesh(src.data)
    kill = [f for f in bm.faces if not keep(f.calc_center_median(), f.normal)]
    bmesh.ops.delete(bm, geom=kill, context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bm.normal_update()
    for v in bm.verts:
        v.co += v.normal * (offset(v.co) if callable(offset) else offset)
    return mesh_obj(name, bm, matname)

def relax_boundary(o, iters=30):
    bm = bmesh.new(); bm.from_mesh(o.data)
    bverts = [v for v in bm.verts if v.is_boundary]
    for _ in range(iters):
        new = {}
        for v in bverts:
            nb = [e.other_vert(v) for e in v.link_edges if e.is_boundary]
            if len(nb) == 2:
                new[v] = v.co * 0.4 + (nb[0].co + nb[1].co) * 0.3
        for v, c in new.items():
            v.co = c
    inner = set(e.other_vert(v) for v in bverts for e in v.link_edges if not e.other_vert(v).is_boundary)
    for _ in range(5):
        for v in inner:
            nb = [e.other_vert(v) for e in v.link_edges]
            v.co = v.co * 0.5 + sum((n.co for n in nb), Vector()) / len(nb) * 0.5
    bm.to_mesh(o.data); bm.free(); o.data.update()

def edge_curve(o, name, radius, matname):
    """A tube along the open boundary edges of mesh o (e.g. gold braid on a vest)."""
    bm = bmesh.new(); bm.from_mesh(o.data)
    adj = {}
    for e in bm.edges:
        if e.is_boundary:
            a, b = e.verts; adj.setdefault(a, []).append(b); adj.setdefault(b, []).append(a)
    seen = set(); chains = []
    for start in adj:
        if start in seen:
            continue
        chain = [start]; seen.add(start); cur = start
        while True:
            nxt = [n for n in adj[cur] if n not in seen]
            if not nxt:
                break
            cur = nxt[0]; chain.append(cur); seen.add(cur)
        chains.append(([v.co.copy() for v in chain], start in adj[cur] and len(chain) > 2))
    bm.free()
    cu = bpy.data.curves.new(name, 'CURVE'); cu.dimensions = '3D'
    cu.bevel_depth = radius; cu.bevel_resolution = 2; cu.use_fill_caps = True
    for pts, closed in chains:
        if len(pts) < 3:
            continue
        sp = cu.splines.new('POLY'); sp.points.add(len(pts) - 1)
        for i, p in enumerate(pts):
            sp.points[i].co = (p.x, p.y, p.z, 1)
        sp.use_cyclic_u = closed
    c = new_obj(name, cu); c.data.materials.append(M(matname))
    c.matrix_world = o.matrix_world
    return c

def lathe(name, prof, seg=40, matname='Shirt'):
    """prof: (unity_y, rx, rz) along the arm (Unity -Y = down the arm), pivot at the origin."""
    bm = bmesh.new(); rows = []
    for (y, rx, rz) in prof:
        rows.append([bm.verts.new(U(math.cos(2 * math.pi * j / seg) * rx, y, math.sin(2 * math.pi * j / seg) * rz))
                     for j in range(seg)])
    for i in range(len(rows) - 1):
        for j in range(seg):
            bm.faces.new((rows[i][j], rows[i][(j + 1) % seg], rows[i + 1][(j + 1) % seg], rows[i + 1][j]))
    return mesh_obj(name, bm, matname)

def loft(name, prof, seg=64, n=2.8, cy=0.0, matname='Shirt', subsurf=True):
    """prof: (unity_y, half_width, half_depth) bottom->top; a closed rounded superellipse loft."""
    bm = bmesh.new(); rows = []
    for (y, w, d) in prof:
        row = []
        for j in range(seg):
            a = 2 * math.pi * j / seg; ca, sa = math.cos(a), math.sin(a)
            k = (abs(ca) ** n + abs(sa) ** n) ** (-1.0 / n)
            row.append(bm.verts.new(U(ca * k * w, y, cy + sa * k * d)))
        rows.append(row)
    for i in range(len(rows) - 1):
        for j in range(seg):
            bm.faces.new((rows[i][j], rows[i][(j + 1) % seg], rows[i + 1][(j + 1) % seg], rows[i + 1][j]))
    bot = bm.verts.new(U(0, prof[0][0] - 0.004, cy)); top = bm.verts.new(U(0, prof[-1][0] + 0.004, cy))
    for j in range(seg):
        bm.faces.new((rows[0][(j + 1) % seg], rows[0][j], bot))
        bm.faces.new((rows[-1][j], rows[-1][(j + 1) % seg], top))
    o = mesh_obj(name, bm, matname)
    if subsurf:
        o.modifiers.new("sub", 'SUBSURF').levels = 1
    return o

def prof_at(prof, y):
    for (y0, w0, d0), (y1, w1, d1) in zip(prof, prof[1:]):
        if y0 <= y <= y1:
            t = (y - y0) / (y1 - y0); return w0 + (w1 - w0) * t, d0 + (d1 - d0) * t
    return (prof[0][1], prof[0][2]) if y < prof[0][0] else (prof[-1][1], prof[-1][2])

def wrap(name, prof, y0, y1, off, matname, open_fn=None, nrows=24, seg=96, n=2.8, cy=0.0, bulge=0.0):
    """A band/vest following the torso loft between heights y0..y1, pushed out by off.
    open_fn(t) -> half-angle (radians) of a front opening at relative height t."""
    bm = bmesh.new(); rows = []
    for i in range(nrows + 1):
        t = i / nrows; y = y0 + (y1 - y0) * t
        w, d = prof_at(prof, y); b = 1 + bulge * math.sin(t * math.pi)
        ph0 = open_fn(t) if open_fn else 0.0
        cnt = seg + 1 if open_fn else seg
        row = []
        for j in range(cnt):
            ph = ph0 + (2 * math.pi - 2 * ph0) * j / seg if open_fn else 2 * math.pi * j / seg
            ca, sa = math.sin(ph), -math.cos(ph)
            k = (abs(ca) ** n + abs(sa) ** n) ** (-1.0 / n)
            row.append(bm.verts.new(U(ca * k * (w * b + off), y, cy - sa * k * (d * b + off))))
        rows.append(row)
    for i in range(nrows):
        r0, r1 = rows[i], rows[i + 1]; m = len(r0)
        for j in range(m - 1 if open_fn else m):
            bm.faces.new((r0[j], r0[(j + 1) % m], r1[(j + 1) % m], r1[j]))
    return mesh_obj(name, bm, matname)


# ---------------------------------------------------------------- body parts
TORSO_MALE = [(0.555, 0.120, 0.090), (0.575, 0.160, 0.115), (0.62, 0.172, 0.125), (0.72, 0.170, 0.123),
              (0.85, 0.166, 0.120), (1.00, 0.188, 0.124), (1.13, 0.222, 0.126), (1.20, 0.258, 0.122),
              (1.255, 0.275, 0.115), (1.295, 0.262, 0.100), (1.322, 0.215, 0.085), (1.340, 0.150, 0.074),
              (1.350, 0.085, 0.062)]
TORSO_BELLY = [(0.555, 0.125, 0.095), (0.575, 0.168, 0.122), (0.62, 0.182, 0.140), (0.72, 0.186, 0.152),
               (0.85, 0.188, 0.155), (1.00, 0.198, 0.142), (1.13, 0.224, 0.128), (1.20, 0.258, 0.122),
               (1.255, 0.272, 0.115), (1.295, 0.258, 0.100), (1.322, 0.212, 0.085), (1.340, 0.150, 0.074),
               (1.350, 0.085, 0.062)]
TORSO_FEMALE = [(0.555, 0.125, 0.095), (0.575, 0.168, 0.120), (0.62, 0.178, 0.125), (0.72, 0.160, 0.112),
                (0.82, 0.140, 0.104), (0.92, 0.150, 0.110), (1.02, 0.172, 0.128), (1.10, 0.190, 0.130),
                (1.18, 0.215, 0.116), (1.24, 0.240, 0.108), (1.285, 0.235, 0.096), (1.315, 0.195, 0.082),
                (1.335, 0.140, 0.070), (1.350, 0.080, 0.058)]

def legs(name="Legs", r_thigh=0.072, r_shin=0.062, matname='Wool'):
    el = []
    for s in (-1, 1):
        el.append(('cap', tuple(U(s * 0.105, 0.605, -0.04)), tuple(U(s * 0.110, 0.600, 0.40)), r_thigh))
        el.append(('cap', tuple(U(s * 0.110, 0.600, 0.40)), tuple(U(s * 0.112, 0.150, 0.43)), r_shin))
    return meta_mesh(name, el, res=0.008, matname=matname)

def shoes(name="Shoes", tufa=False):
    el = []
    for s in (-1, 1):
        el.append(('ell', tuple(U(s * 0.112, 0.062, 0.48)), (0.070, 0.135, 0.060)))
        el.append(('ell', tuple(U(s * 0.112, 0.070, 0.42)), (0.068, 0.070, 0.066)))
        el.append(('cap', tuple(U(s * 0.112, 0.070, 0.58)), tuple(U(s * 0.112, 0.115, 0.645)), 0.019))
    o = meta_mesh(name, el, res=0.008, matname='Leather')
    ib = add_mat(o, M('Braid'))
    for p in o.data.polygons:
        if p.center.z < 0.022:
            p.material_index = ib
    if tufa:      # red pompoms on the toes (south)
        meta_mesh(name + "Tufa", [('ell', tuple(U(s * 0.112, 0.128, 0.655)), (0.030, 0.030, 0.030)) for s in (-1, 1)],
                  res=0.006, matname='Belt')
    return o

def neck(name="Neck", r=(0.088, 0.082)):
    bm = bmesh.new(); top = U(0, 1.52, 0.0); bot = U(0, 1.27, -0.01); rows = []
    for i in range(9):
        t = i / 8; cz = top.z + (bot.z - top.z) * t; cy = top.y + (bot.y - top.y) * t
        rx = r[0] + 0.014 * t ** 2; ry = r[1] + 0.010 * t ** 2
        rows.append([bm.verts.new((math.cos(2 * math.pi * j / 32) * rx, cy + math.sin(2 * math.pi * j / 32) * ry, cz))
                     for j in range(32)])
    for i in range(8):
        for j in range(32):
            bm.faces.new((rows[i][j], rows[i][(j + 1) % 32], rows[i + 1][(j + 1) % 32], rows[i + 1][j]))
    return mesh_obj(name, bm, 'Skin')

def collar(name="Collar", r=0.092, matname='Shirt'):
    bm = bmesh.new(); rows = []
    for y in (1.330, 1.355, 1.375):
        rows.append([bm.verts.new((math.cos(math.radians(-90 + 14 + j * 332 / 48)) * r,
                                   -0.005 + math.sin(math.radians(-90 + 14 + j * 332 / 48)) * r * 0.92, y))
                     for j in range(49)])
    for i in range(2):
        for j in range(48):
            bm.faces.new((rows[i][j], rows[i][j + 1], rows[i + 1][j + 1], rows[i + 1][j]))
    o = mesh_obj(name, bm, matname)
    o.modifiers.new("thick", 'SOLIDIFY').thickness = 0.006
    return o

def vest(prof, name="Vest", opening=lambda t: 0.10 + 0.50 * t ** 1.5, y0=0.775, y1=1.338):
    v = wrap(name, prof, y0, y1, 0.010, 'Vest', open_fn=opening, nrows=22, seg=72)
    s = v.modifiers.new("thick", 'SOLIDIFY'); s.thickness = 0.008; s.offset = 1
    edge_curve(v, name + "Trim", 0.0055, 'Gold')
    return v

def sash(prof, name="Brez", y0=0.63, y1=0.80, matname='Belt'):
    b = wrap(name, prof, y0, y1, 0.016, matname, bulge=0.03, nrows=10)
    s = b.modifiers.new("thick", 'SOLIDIFY'); s.thickness = 0.006; s.offset = 1
    return b

def hand(name, side):
    """Mitten hand curled round the tea glass, whose axis is the local Unity Z at the hand origin."""
    def P(x, y, z):
        return tuple(U(side * x, y, z))
    el = [('cap', P(0.035, 0.075, 0.0), P(0.050, 0.020, 0.0), 0.028),
          ('ell', P(0.056, -0.010, 0.0), (0.018, 0.044, 0.044))]
    for a0, a1 in ((-40, -95), (-95, -145), (-145, -180)):
        r0, r1 = math.radians(a0), math.radians(a1)
        for zf in (0.022, -0.012):
            el.append(('cap', P(math.cos(r0) * 0.056, math.sin(r0) * 0.056 - 0.012, zf),
                       P(math.cos(r1) * 0.052, math.sin(r1) * 0.052 - 0.012, zf), 0.019))
    el.append(('cap', P(0.040, 0.014, 0.040), P(0.008, 0.042, 0.048), 0.014))
    el.append(('cap', P(0.008, 0.042, 0.048), P(-0.018, 0.044, 0.044), 0.012))
    return meta_mesh(name, el, res=0.005, matname='Skin')

# where the cigarette sits between the fingers, in hand space (Unity axes, before the hand's 0.9 scale; x is mirrored per side)
CIG_GRIP = (-0.015, -0.094, 0.002)

def hand_smoke(name, side):
    """The same mitten hand, open: index and middle finger hold a cigarette, the others are curled."""
    def P(x, y, z):
        return tuple(U(side * x, y, z))
    el = [('cap', P(0.0, 0.075, 0.0), P(0.0, 0.030, 0.0), 0.028),
          ('ell', P(0.0, -0.006, 0.0), (0.040, 0.021, 0.044))]
    chains = [([(-0.026, -0.036, 0.000), (-0.034, -0.072, 0.005), (-0.034, -0.108, 0.000)], 0.0125),   # index
              ([(0.002, -0.040, 0.000), (0.005, -0.078, 0.005), (0.004, -0.114, 0.000)], 0.0125),      # middle
              ([(0.020, -0.036, 0.000), (0.023, -0.064, -0.010), (0.019, -0.052, -0.028)], 0.0130),    # ring
              ([(0.034, -0.028, 0.000), (0.037, -0.050, -0.010), (0.032, -0.040, -0.026)], 0.0115),    # little
              ([(-0.028, 0.016, -0.004), (-0.048, -0.016, -0.012), (-0.042, -0.046, -0.020)], 0.0130)] # thumb
    for pts, r in chains:
        for a, b in zip(pts, pts[1:]):
            el.append(('cap', P(*a), P(*b), r))
    return meta_mesh(name, el, res=0.004, matname='Skin')

def arm(side, tag, sleeve='Shirt', cuff='Gold', pose=True):
    """side: Unity x sign (-1 left, +1 right). UpperArm origin = shoulder pivot, Forearm origin = elbow."""
    up = lathe("UpperArm_" + tag, [(0.072, 0.0002, 0.0002), (0.06, 0.040, 0.040), (0.035, 0.062, 0.062),
                                   (0.0, 0.070, 0.070), (-0.04, 0.066, 0.066), (-0.20, 0.060, 0.060),
                                   (-0.33, 0.057, 0.057), (-0.38, 0.040, 0.040), (-0.395, 0.0002, 0.0002)], matname=sleeve, seg=24)
    fo = lathe("Forearm_" + tag, [(0.06, 0.0002, 0.0002), (0.05, 0.036, 0.036), (0.02, 0.055, 0.055),
                                  (-0.05, 0.056, 0.056), (-0.25, 0.058, 0.058), (-0.296, 0.059, 0.059),
                                  (-0.300, 0.0605, 0.0605), (-0.318, 0.0605, 0.0605), (-0.326, 0.050, 0.050),
                                  (-0.332, 0.034, 0.034), (-0.334, 0.0002, 0.0002)], matname=sleeve, seg=24)
    if cuff:
        ci = add_mat(fo, M(cuff))
        for p in fo.data.polygons:
            if -0.327 < p.center.z < -0.298:
                p.material_index = ci
    for o in (up, fo):
        o.modifiers.new("sub", 'SUBSURF').levels = 1
    h = (hand if side > 0 else hand_smoke)("Hand_" + tag, side)
    h.parent = fo; h.location = U(0, -HAND_DROP, 0); h.scale = (0.9, 0.9, 0.9)
    up.location = U(side * SHOULDER_X, SHOULDER_Y, SHOULDER_Z)
    fo.parent = up; fo.location = U(0, -ELBOW_DROP, 0)
    if pose:
        up.rotation_euler = (math.radians(REST_UPPER), 0, math.radians(REST_YAW * side))
        fo.rotation_euler = (math.radians(REST_FORE - REST_UPPER), 0, 0)
    return up, fo, h


# ---------------------------------------------------------------- head
def dome_cap(head, name="Plis", center=(0, 0.006, 0.050), axes=(0.136, 0.142, 0.128), cut=(0.070, -0.035),
             matname='Felt', band=True, cone=0.0, thickness=0.007):
    """A smooth cap: an ellipsoid (optionally drawn up into a cone) cut by the plane z = cut0 + cut1*y/0.13 (head space)."""
    for n in (name, name + "Band"):
        o = find_here(n)
        if o:
            bpy.data.objects.remove(o, do_unlink=True)
    cx, cy, cz = center; A, B, C = axes
    def pt(ph, th):
        ux, uy, uz = math.sin(ph) * math.cos(th), math.sin(ph) * math.sin(th), math.cos(ph)
        sx = 1.0 - (cone * uz ** 1.4 if (cone and uz > 0) else 0.0)
        return Vector((cx + A * ux * sx, cy + B * uy * sx, cz + C * uz))
    def below(p):
        return p.z - (cut[0] + cut[1] * p.y / 0.13)
    # the grid follows the rim: for each direction find where the surface meets the cut plane
    seg, rings = 72, 22
    bm = bmesh.new()
    pole = bm.verts.new(pt(0.0, 0.0))
    grid = []
    for j in range(seg):
        th = 2 * math.pi * j / seg
        lo, hi = 0.0, math.pi
        for _ in range(40):
            mid = (lo + hi) / 2
            if below(pt(mid, th)) > 0: lo = mid
            else: hi = mid
        grid.append([bm.verts.new(pt(lo * (i / rings), th)) for i in range(1, rings + 1)])
    for j in range(seg):
        a, b = grid[j], grid[(j + 1) % seg]
        bm.faces.new((pole, b[0], a[0]))
        for i in range(rings - 1):
            bm.faces.new((a[i], b[i], b[i + 1], a[i + 1]))
    bm.normal_update(); bm.faces.ensure_lookup_table()
    if bm.faces[0].normal.dot(bm.faces[0].calc_center_median() - Vector(center)) < 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
    o = mesh_obj(name, bm, matname); o.parent = head
    s = o.modifiers.new("thick", 'SOLIDIFY'); s.thickness = thickness; s.offset = -1
    if band:
        b = edge_curve(o, name + "Band", 0.0055, band if isinstance(band, str) else matname)
        b.parent = head; b.matrix_world = head.matrix_world
    return o

def simple_head(head, a=0.128, b=0.132, c=0.158, moustache="normal", smile=True, cap="plis",
                hair="short", brow=0.0062, brow_lift=0.0, lashes=False):
    for ch in list(head.children):
        bpy.data.objects.remove(ch, do_unlink=True)
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=48, v_segments=36, radius=1.0)
    for v in bm.verts:
        ux, uy, uz = v.co
        x, y, z = a * ux, b * uy, c * uz
        if uz < 0: x *= 1 + 0.07 * math.sin(-uz * math.pi)
        if uz < 0 and uy > 0: y *= 1 - 0.25 * (-uz) * uy
        if uy < 0: y *= 1 - 0.06 * max(0, uz)
        v.co = Vector((x, y, z))
    old = head.data; me = bpy.data.meshes.new("Head"); bm.to_mesh(me); bm.free()
    head.data = me; bpy.data.meshes.remove(old)
    head.data.materials.append(M('Skin')); smooth_shade(head)
    head.scale = (1, 1, 1)
    bvh = BVHTree.FromObject(head, bpy.context.evaluated_depsgraph_get())
    surf = lambda x, z: bvh.ray_cast(Vector((x, -0.5, z)), Vector((0, 1, 0)))[0]
    side_hit = lambda y, z, s: bvh.ray_cast(Vector((0.5 * s, y, z)), Vector((-s, 0, 0)))[0]
    kids = []
    for s in (1, -1):
        t = "L" if s > 0 else "R"
        p = surf(0.043 * s, 0.012)
        kids.append(meta_mesh("Eye_" + t, [('ell', (p.x, p.y + 0.004, p.z), (0.0155, 0.009, 0.0215))], res=0.002, matname='Pupil'))
        kids.append(meta_mesh("EyeGlint_" + t, [('ell', (p.x + 0.005 * s, p.y - 0.0045, p.z + 0.009), (0.0042, 0.0024, 0.0042))], res=0.0015, matname='EyeWhite'))
        if lashes:      # a little flick at the outer corner
            q0 = surf(0.056 * s, 0.026); q1 = Vector((0.066 * s, q0.y + 0.006, 0.034))
            kids.append(meta_mesh("Lash_" + t, [('cap', (q0.x, q0.y + 0.002, q0.z), tuple(q1), 0.0026)], res=0.0012, matname='Pupil'))
        pts = []
        for i in range(6):
            u = i / 5.0
            x = (0.024 + 0.040 * u) * s; z = 0.048 + brow_lift + 0.008 * math.sin(u * math.pi) - 0.004 * u
            q = surf(x, z); pts.append(Vector((q.x, q.y + 0.002, q.z)))
        kids.append(meta_mesh("Brow_" + t, [('cap', tuple(p0), tuple(p1), brow * (1 - 0.12 * i))
                                            for i, (p0, p1) in enumerate(zip(pts, pts[1:]))], res=0.0022, matname='Hair'))
        q = side_hit(0.01, -0.005, s)
        kids.append(meta_mesh("Ear_" + t, [('ell', (q.x + 0.002 * s, q.y + 0.006, q.z), (0.012, 0.022, 0.033))], res=0.0025))
    q = surf(0.0, -0.022)
    kids.append(meta_mesh("Nose", [('ell', (0, q.y - 0.006, -0.024), (0.020, 0.018, 0.017))], res=0.0022))
    if moustache:
        big = {"normal": 1.0, "big": 1.3, "thin": 0.7}[moustache]
        el = []
        for s in (1, -1):
            pts = [(0.004, -0.050, 0.0105), (0.022, -0.054, 0.0105), (0.040, -0.062, 0.0085), (0.054, -0.060, 0.0060), (0.060, -0.052, 0.0045)]
            if moustache == "big":
                pts = [(0.004, -0.050, 0.012), (0.024, -0.056, 0.012), (0.044, -0.068, 0.010), (0.058, -0.078, 0.0075), (0.064, -0.088, 0.0055)]
            P = []
            for x, z, r in pts:
                qq = surf(s * min(x, 0.05), z); P.append((Vector((s * x, qq.y - 0.002 + 0.006 * (x / 0.06) ** 2, z)), r * big ** 0.5))
            for (p0, r0), (p1, r1) in zip(P, P[1:]):
                el.append(('cap', tuple(p0), tuple(p1), (r0 + r1) / 2))
        kids.append(meta_mesh("Moustache", el, res=0.0022, matname='Hair'))
    if smile:
        P = []
        for i in range(7):
            u = (i / 6.0) * 2 - 1
            x = 0.022 * u; z = -0.083 + 0.006 * u * u
            qq = surf(x, z); P.append(Vector((x, qq.y + 0.0015, z)))
        kids.append(meta_mesh("Mouth", [('cap', tuple(p0), tuple(p1), 0.0026) for p0, p1 in zip(P, P[1:])], res=0.0015, matname='Lip'))
    if hair:
        def hair_keep(cn, n):
            x, y, z = cn
            if hair == "full":                       # whole scalp with a hairline over the forehead
                if y < -0.05 and z < 0.085 - 0.25 * abs(x): return False
                if y < 0.0 and z < -0.02: return False
                return z > -0.03 - 0.05 * max(0.0, y / 0.13)
            if z < -0.03 - 0.05 * max(0.0, y / 0.13): return False
            if y < -0.06: return False
            if y < 0.0 and z < -0.02: return False
            return True
        h = shell("Hair", head, hair_keep, 0.006 if hair != "full" else 0.009, 'Hair')
        relax_boundary(h, 40)
        sol = h.modifiers.new("thick", 'SOLIDIFY'); sol.thickness = 0.004; sol.offset = -1
        kids.append(h)
        if hair == "full":   # a soft quiff
            kids.append(meta_mesh("Quiff", [('ell', (0.02, -0.07, 0.125), (0.060, 0.045, 0.028)),
                                            ('ell', (-0.03, -0.04, 0.140), (0.055, 0.050, 0.025))], res=0.004, matname='Hair'))
    for k in kids:
        k.parent = head; k.matrix_world = head.matrix_world.copy()
    if cap == "plis":
        dome_cap(head, center=(0, 0.006, 0.050), axes=(a + 0.008, b + 0.010, c - 0.030), cut=(0.070, -0.035))
    elif cap == "qeleshe":
        dome_cap(head, name="Qeleshe", center=(0, 0.006, 0.045), axes=(a + 0.006, b + 0.008, c + 0.035), cut=(0.070, -0.035), cone=0.30)
    return head


# ---------------------------------------------------------------- characters
def clear(name):
    c = coll(name)
    for o in list(c.all_objects):
        d = o.data
        bpy.data.objects.remove(o, do_unlink=True)
        if d is not None and d.users == 0:
            if isinstance(d, bpy.types.Mesh): bpy.data.meshes.remove(d)
            elif isinstance(d, bpy.types.Curve): bpy.data.curves.remove(d)
    CUR["coll"] = name
    return c

def make_head(**kw):
    me = bpy.data.meshes.new("Head"); h = new_obj("Head", me)
    h.location = U(*HEAD_POS)
    simple_head(h, **kw)
    h.scale = (HEAD_SCALE,) * 3
    return h

def fustanella(name="Fustanella"):
    """The white pleated kilt, seated: from the waist it flares out over the thighs and the stool."""
    bm = bmesh.new(); seg, nrows = 128, 14; rows = []
    for i in range(nrows + 1):
        t = i / nrows; row = []
        for j in range(seg):
            ph = 2 * math.pi * j / seg
            ca, sa = math.sin(ph), math.cos(ph)              # sa = 1 at the front
            w0, d0 = prof_at(TORSO_MALE, 0.70)
            fr = max(0.0, sa)
            yb = 0.53 + 0.125 * fr ** 1.5                     # hem height: over the knees at the front
            rx1, ry1 = 0.30, 0.30 if sa > 0 else 0.30
            zc1 = 0.20 * fr ** 0.8 - 0.02
            e = t ** 0.7
            pl = 1 + 0.028 * math.sin(32 * ph) * e
            x = ca * ((w0 + 0.018) * (1 - e) + rx1 * e) * pl
            z = sa * ((d0 + 0.018) * (1 - e) + ry1 * e) * pl + zc1 * e * fr
            y = 0.71 + (yb - 0.71) * t ** 1.6
            row.append(bm.verts.new(U(x, y, z)))
        rows.append(row)
    for i in range(nrows):
        for j in range(seg):
            bm.faces.new((rows[i][j], rows[i][(j + 1) % seg], rows[i + 1][(j + 1) % seg], rows[i + 1][j]))
    o = mesh_obj(name, bm, 'Wool')
    s = o.modifiers.new("thick", 'SOLIDIFY'); s.thickness = 0.006; s.offset = 1
    return o

def bell_skirt(name="Xhubleta", top=0.80):
    """The black bell skirt, seated: over the lap and down to the floor, with a red striped apron in front."""
    bm = bmesh.new(); seg, nrows = 96, 24; rows = []
    for i in range(nrows + 1):
        t = i / nrows; row = []
        for j in range(seg):
            ph = 2 * math.pi * j / seg; ca, sa = math.sin(ph), math.cos(ph)
            w0, d0 = prof_at(TORSO_FEMALE, top)
            A = Vector((ca * (w0 + 0.014), top, sa * (d0 + 0.014)))
            fr = max(0.0, sa); bk = max(0.0, -sa)
            hx = ca * 0.36; hz = sa * (0.30 + 0.30 * fr) + 0.04
            B = Vector((hx, 0.03, hz))
            Cy = 0.66 + 0.10 * fr - 0.06 * bk
            Cv = Vector((hx * 0.98, Cy, hz * (1.0 if fr > 0 else 0.95)))
            Pp = A * (1 - t) ** 2 + Cv * 2 * (1 - t) * t + B * t * t
            fl = 1 + 0.012 * math.sin(14 * ph) * t                  # soft folds
            row.append(bm.verts.new(U(Pp.x * fl, Pp.y, Pp.z * fl)))
        rows.append(row)
    for i in range(nrows):
        for j in range(seg):
            bm.faces.new((rows[i][j], rows[i][(j + 1) % seg], rows[i + 1][(j + 1) % seg], rows[i + 1][j]))
    sk = mesh_obj(name, bm, 'Skirt')
    s = sk.modifiers.new("thick", 'SOLIDIFY'); s.thickness = 0.006; s.offset = 1
    # apron: the front faces of the skirt, a little in front of it
    def keep(c, n):
        v = Vector((-c.x, c.z, -c.y))                    # back to Unity
        return abs(v.x) < 0.15 + 0.10 * (0.8 - v.y) / 0.8 and v.z > 0.05 and n.y < -0.3
    ap = shell("Apron", sk, keep, 0.008, 'Apron')
    relax_boundary(ap, 20)
    edge_curve(ap, "ApronTrim", 0.005, 'Gold')
    # dark stripes running down the apron, laid on its surface
    bvh = BVHTree.FromObject(ap, bpy.context.evaluated_depsgraph_get())
    cu = bpy.data.curves.new("ApronStripes", 'CURVE'); cu.dimensions = '3D'
    cu.bevel_depth = 0.0065; cu.bevel_resolution = 1
    for xs in (-0.075, 0.0, 0.075):
        pts = []
        for i in range(30):
            y = 0.74 - 0.66 * i / 29
            hit = bvh.ray_cast(U(xs, y, 1.5), Vector((0, 1, 0)))[0]
            if hit: pts.append(hit + Vector((0, -0.004, 0)))
        if len(pts) > 2:
            sp = cu.splines.new('POLY'); sp.points.add(len(pts) - 1)
            for i, p in enumerate(pts): sp.points[i].co = (p.x, p.y, p.z, 1)
    st = new_obj("ApronStripes", cu); st.data.materials.append(M('Braid'))
    s = ap.modifiers.new("thick", 'SOLIDIFY'); s.thickness = 0.004; s.offset = 1
    return sk

def shami(head, name="Shami"):
    """White headscarf: a cap over the head and a drape down the back, a red border and coins on the brow."""
    # front edge across the top of the forehead, sides over the ears, back down to the nape
    cap = dome_cap(head, name=name, center=(0, 0.010, 0.030), axes=(0.142, 0.150, 0.150), cut=(-0.020, -0.090),
                   band='Apron', thickness=0.006)
    # drape from the back of the head down over the shoulders (built in world space, then parented)
    bm = bmesh.new(); rows = []; nr, ns = 12, 24
    for i in range(nr + 1):
        t = i / nr
        y = 1.50 - 0.30 * t; zb = -0.07 - 0.08 * t
        half = 0.10 + 0.13 * t
        row = []
        for j in range(ns + 1):
            u = j / ns * 2 - 1
            x = u * half
            z = zb - 0.06 * (1 - u * u) * (0.4 + t) + 0.05 * u * u
            row.append(bm.verts.new(U(x, y, z)))
        rows.append(row)
    for i in range(nr):
        for j in range(ns):
            bm.faces.new((rows[i][j], rows[i][j + 1], rows[i + 1][j + 1], rows[i + 1][j]))
    d = mesh_obj(name + "Drape", bm, 'Felt')
    s = d.modifiers.new("thick", 'SOLIDIFY'); s.thickness = 0.006
    d.modifiers.new("sub", 'SUBSURF').levels = 1
    # gold coins across the brow
    bvh = BVHTree.FromObject(head, bpy.context.evaluated_depsgraph_get())
    el = []
    for k in range(-3, 4):
        x = k * 0.020
        hit = bvh.ray_cast(Vector((x, -0.5, 0.080 - 0.0012 * k * k)), Vector((0, 1, 0)))[0]
        if hit: el.append(('ell', (hit.x, hit.y - 0.013, hit.z - 0.004), (0.0075, 0.003, 0.0075)))
    coins = meta_mesh(name + "Coins", el, res=0.0015, matname='Gold')
    coins.parent = head; coins.matrix_world = head.matrix_world.copy()
    return cap

def plaits(name="Plaits"):
    # two plaits that lie on the front of the bodice: every bead sits just outside the vest
    def front(x, y):                       # the vest's surface at this point of the chest
        w, d = prof_at(TORSO_FEMALE, y)
        w += 0.018; d += 0.018
        return d * max(0.0, 1 - (abs(x) / w) ** 2.8) ** (1 / 2.8)
    # a fine path from under the edge of the headscarf, along the cheek (in front of the ear), over the shoulder and down
    # the chest; then evenly spaced beads along it
    head = find_here("Head"); bpy.context.view_layer.update()
    hv = [head.matrix_world @ v.co for v in head.data.vertices]
    tree = BVHTree.FromPolygons(hv, [tuple(p.vertices) for p in head.data.polygons])
    def cheek(y, z):
        hit = tree.ray_cast(U(-0.6, y, z), Vector((-1, 0, 0)))[0]          # from the side, towards the middle
        return abs(hit.x) if hit else 0.0
    N = 110; path = []
    for i in range(N + 1):
        t = i / N; y = 1.618 - 0.568 * t
        x = 0.112 + 0.012 * t; z = 0.058 + 0.035 * t
        if y > 1.44:
            x = max(x, cheek(y, z) + (0.0235 if y < 1.548 else 0.0235 - 0.042 * min(1.0, (y - 1.548) / 0.050)))
        path.append([x, y, max(z, front(x, y) + 0.034) if y < 1.40 else z])
    zs = [p[2] for p in path]; xs = [p[0] for p in path]
    for _ in range(60):                    # smoothing may only push outwards, never into the vest or the cheek
        sm = [zs[0]] + [(zs[k - 1] + 2 * zs[k] + zs[k + 1]) / 4 for k in range(1, N)] + [zs[N]]
        zs = [max(a, b) for a, b in zip(sm, [p[2] for p in path])]
        sx = [xs[0]] + [(xs[k - 1] + 2 * xs[k] + xs[k + 1]) / 4 for k in range(1, N)] + [xs[N]]
        xs = [max(a, b) if p[1] < 1.545 else p[0] for a, b, p in zip(sx, [p[0] for p in path], path)]
    path = [[x, p[1], p[2]] for x, p in zip(xs, path)]
    pts = [Vector((p[0], p[1], z)) for p, z in zip(path, zs)]
    run = [0.0]
    for a, b in zip(pts, pts[1:]): run.append(run[-1] + (b - a).length)
    count = int(round(run[-1] / 0.040)); el, tas = [], []
    for s in (-1, 1):
        for k in range(count + 1):
            want = run[-1] * k / count
            m = next(q for q in range(len(run)) if run[q] >= want - 1e-9)
            p, r = pts[m], 0.022 - 0.004 * k / count
            el.append(('ell', tuple(U(s * p.x, p.y, p.z)), (r, r - 0.002, 0.025)))
        e = pts[-1]
        tas.append(('ell', tuple(U(s * e.x, e.y - 0.034, max(e.z, front(e.x, e.y - 0.034) + 0.030))), (0.018, 0.018, 0.026)))
    meta_mesh(name, el, res=0.004, matname='Hair')
    meta_mesh(name + "Tassel", tas, res=0.004, matname='Apron')

def necklace(name="Gjerdan"):
    el = []
    for k in range(-4, 5):
        a = math.radians(k * 13)
        el.append(('ell', tuple(U(math.sin(a) * 0.11, 1.30 - 0.025 * math.cos(a) ** 8 + 0.0, math.cos(a) * 0.105 + 0.005)),
                   (0.012, 0.004, 0.012)))
    meta_mesh(name, el, res=0.002, matname='Gold')

CHARACTERS = {
    # name: (torso, head kwargs, extras)
    "Plis_Man":    dict(torso=TORSO_MALE, head=dict(cap="plis"), kilt=False),
    "Qeleshe_Man": dict(torso=TORSO_MALE, head=dict(cap="qeleshe"), kilt=True),
    "Young_Man":   dict(torso=TORSO_MALE, head=dict(cap=None, hair="full", moustache="thin", brow=0.0058), kilt=False),
    "Elder":       dict(torso=TORSO_BELLY, head=dict(cap="plis", moustache="big", brow=0.0080, brow_lift=0.004), kilt=False),
    "Woman":       dict(torso=TORSO_FEMALE, head=dict(cap=None, hair=None, moustache=None, brow=0.0048, brow_lift=0.004, lashes=True), female=True),
}

def build(name):
    materials()
    cfg = CHARACTERS[name]
    clear(name)
    for c in bpy.data.collections:          # show only this character
        if c.name in CHARACTERS:
            lc = bpy.context.view_layer.layer_collection.children.get(c.name)
            if lc: lc.exclude = (c.name != name)
    torso = cfg["torso"]; female = cfg.get("female", False)
    loft("Torso", torso)
    if female:
        shoes()
        bell_skirt()
        vest(torso, opening=lambda t: 0.05 + 0.30 * t ** 2, y0=0.80, y1=1.30)     # the red bodice
        sash(torso, y0=0.77, y1=0.84, matname='Belt')
        necklace()
    else:
        legs(); shoes(tufa=cfg.get("kilt", False))
        vest(torso)
        sash(torso)
        if cfg.get("kilt"): fustanella()
    collar(); neck()
    h = make_head(**cfg["head"])
    if female:
        shami(h); plaits()
    for side, tag in ((-1, "L"), (1, "R")):
        arm(side, tag)
    return h


# ---------------------------------------------------------------- export
def _baked(o, m, cap=None):
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg)
    me.transform(m)
    if m.determinant() < 0: me.flip_normals()
    n = sum(len(p.vertices) - 2 for p in me.polygons)
    if cap and n > cap:
        tmp = bpy.data.objects.new("_dec", me); bpy.context.scene.collection.objects.link(tmp)
        tmp.modifiers.new("dec", 'DECIMATE').ratio = cap / n
        me2 = bpy.data.meshes.new_from_object(tmp.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        bpy.data.objects.remove(tmp, do_unlink=True); bpy.data.meshes.remove(me); me = me2
    return me

def _join(name, meshes, c):
    bm = bmesh.new(); mats = []
    for me in meshes:
        remap = []
        for m in me.materials:
            if m.name not in [x.name for x in mats]: mats.append(m)
            remap.append([x.name for x in mats].index(m.name))
        t = bmesh.new(); t.from_mesh(me)
        for f in t.faces:
            f.material_index = remap[f.material_index] if remap else 0; f.smooth = True
        tm = bpy.data.meshes.new("_t"); t.to_mesh(tm); t.free()
        bm.from_mesh(tm); bpy.data.meshes.remove(tm); bpy.data.meshes.remove(me)
    out = bpy.data.meshes.new(name); bm.to_mesh(out); bm.free()
    for m in mats: out.materials.append(m)
    o = bpy.data.objects.new(name, out); c.objects.link(o)
    return o

# what stays on the chair while the upper body leans
LOWER = ("Legs", "Shoes", "Fustanella", "Xhubleta", "Apron")

BUDGET = {"Head": 2000, "Legs": 1600, "Shoes": 1200, "Torso": 2000, "Vest": 2400, "Xhubleta": 2800, "Apron": 1000,
          "Fustanella": 2800, "Hair": 1400, "Shami": 1600, "ShamiDrape": 800, "Plaits": 1800, "Plis": 900,
          "Qeleshe": 1000, "Brez": 900, "VestTrim": 900, "Neck": 500, "Collar": 500, "Moustache": 500, "Quiff": 600}

def show_collection(name):
    lc = bpy.context.view_layer.layer_collection.children.get(name)
    assert lc is not None, name + " is not in the scene"
    lc.exclude = False; lc.hide_viewport = False
    bpy.context.view_layer.update()

def check_fbx(path):
    """Re-imports an exported file: the bounds of every part, and the materials of any piece that is inside out."""
    before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]; bpy.context.view_layer.update()
    out = {}
    for o in new:
        if o.type != 'MESH': continue
        bm = bmesh.new(); bm.from_mesh(o.data)
        bad = [o.data.materials[c[0].material_index].name.split('.')[0] for c in pieces(bm) if outwardness(c) < -1e-9]
        bm.free()
        P = [o.matrix_world @ v.co for v in o.data.vertices]
        out[o.name.split('.')[0]] = ([round(min(q[i] for q in P), 3) for i in range(3)],
                                     [round(max(q[i] for q in P), 3) for i in range(3)], bad)
    for o in new:
        d = o.data; bpy.data.objects.remove(o, do_unlink=True)
        if d is not None and d.users == 0 and isinstance(d, bpy.types.Mesh): bpy.data.meshes.remove(d)
    return out

def export(name, path=None):
    path = path or os.path.join(FBX_DIR, name + ".fbx")
    src = bpy.data.collections[name]
    show_collection(name)
    ex = bpy.data.collections.get("_Export") or bpy.data.collections.new("_Export")
    if ex.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(ex)
    show_collection(ex.name)
    for o in list(ex.objects): bpy.data.objects.remove(o, do_unlink=True)
    objs = list(src.all_objects)
    saved = {o: o.rotation_euler.copy() for o in objs if o.name.startswith(("UpperArm_", "Forearm_"))}
    for o in saved: o.rotation_euler = (0, 0, 0)
    renamed, original = {}, {}
    for o in list(bpy.data.objects):                   # free the clean names (every character uses them)
        original[o] = o.name; renamed[o] = base_name(o); o.name = o.name + "__src"
    bpy.context.view_layer.update()
    try:
        arms = ("UpperArm_", "Forearm_", "Hand_")
        # the head (with everything on it) turns at the neck; the eyes close for a blink
        head = next(o for o in objs if renamed[o] == "Head")
        def descendants(o):
            out = []
            for c in o.children:
                out.append(c); out += descendants(c)
            return out
        head_set = set([head] + descendants(head))
        eye_set = set(o for o in head_set if renamed[o].startswith(("Eye_", "EyeGlint_", "Lash_")))
        neck = U(0.0, NECK_PIVOT_Y, 0.0)
        eye_objs = [o for o in eye_set if renamed[o].startswith("Eye_")]
        eye_pts = [o.matrix_world @ v.co for o in eye_objs for v in o.data.vertices]
        eye_pivot = sum(eye_pts, Vector()) / max(1, len(eye_pts))
        meshes, head_meshes, eye_meshes, braid_meshes, lower_meshes = [], [], [], [], []
        for o in objs:
            base = renamed[o]
            if o.type not in ('MESH', 'CURVE') or base.startswith(arms) or o.hide_render: continue
            if base.startswith("Plaits"):
                braid_meshes.append(_baked(o, o.matrix_world.copy(), BUDGET.get(base, 400)))
            elif base.startswith(LOWER):
                lower_meshes.append(_baked(o, o.matrix_world.copy(), BUDGET.get(base, 400)))
            elif o in eye_set:
                eye_meshes.append(_baked(o, Matrix.Translation(-eye_pivot) @ o.matrix_world, 300))
            elif o in head_set:
                head_meshes.append(_baked(o, Matrix.Translation(-neck) @ o.matrix_world, BUDGET.get(base, 400)))
            else:
                meshes.append(_baked(o, o.matrix_world.copy(), BUDGET.get(base, 400)))
        root = bpy.data.objects.new(name, None); ex.objects.link(root)
        body = _join("Body", meshes, ex); body.parent = root
        lo = _join("Lower", lower_meshes, ex); lo.parent = root
        if braid_meshes:
            br = _join("Braids", braid_meshes, ex); br.parent = root
        hd = _join("Head", head_meshes, ex); hd.parent = root; hd.location = neck
        ey = _join("Eyes", eye_meshes, ex); ey.parent = root; ey.location = eye_pivot
        for tag in ("L", "R"):
            up = next(o for o in objs if renamed[o] == "UpperArm_" + tag)
            fo = next(o for o in objs if renamed[o] == "Forearm_" + tag)
            hd = next(o for o in objs if renamed[o] == "Hand_" + tag)
            ue = _join("UpperArm_" + tag, [_baked(up, Matrix.Identity(4))], ex)
            fe = _join("Forearm_" + tag, [_baked(fo, Matrix.Identity(4)), _baked(hd, hd.matrix_local.copy(), 2600)], ex)
            ue.parent = root; ue.location = up.location.copy()
            # flat hierarchy: the FBX exporter misplaces nested children when it bakes the axis conversion;
            # AvatarView parents the forearm to the elbow pivot itself
            fe.parent = root; fe.location = up.location + fo.location
        for o in bpy.context.selected_objects: o.select_set(False)
        for o in ex.objects: o.select_set(True)
        bpy.context.view_layer.objects.active = root
        os.makedirs(os.path.dirname(path), exist_ok=True)
        bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'EMPTY', 'MESH'},
                                 apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True,
                                 axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', add_leaf_bones=False,
                                 bake_anim=False, path_mode='STRIP')
        stats = {o.name: tris(o) for o in ex.objects if o.type == 'MESH'}
    finally:
        for o in list(ex.objects):
            d = o.data; bpy.data.objects.remove(o, do_unlink=True)
            if d: bpy.data.meshes.remove(d)
        for o, n in original.items(): o.name = n
        for o, r in saved.items(): o.rotation_euler = r
    return stats
