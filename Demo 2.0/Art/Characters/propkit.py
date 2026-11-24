"""Props for the card room (run inside Blender, after charkit.py for its helpers):
   exec(open(r"...\\charkit.py").read()); exec(open(r"...\\propkit.py").read()); build_props(); export_props()

PokerTable  - turned wooden table: flat rail (the kilim ring of the game lies on it), bullnose edge, gold inlay, pedestal, plinth
Chair       - carved wooden chair with a cushion, seat top at 0.50 m (the avatars sit at that height)
TeaGlass    - faceted tea glass in a brass holder with a handle (the tea itself is drawn by the game)
All coordinates in Unity space through U(); every part is a direct child of the root (see charkit.export).
"""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix

PROPS_DIR = r"c:\Users\Nart\Demo 2.0\Assets\Resources\Props"

def prop_materials():
    mat('Wood', (0.22, 0.12, 0.07), 0.35); mat('WoodDark', (0.13, 0.07, 0.045), 0.25)
    mat('Gold', (0.85, 0.62, 0.22), 0.35, 0.9); mat('Brass', (0.80, 0.60, 0.25), 0.25, 0.9)
    mat('Glass', (0.85, 0.92, 0.95), 0.05); mat('Cushion', (0.60, 0.07, 0.08), 0.85); mat('Tea', (0.55, 0.16, 0.04), 0.1)

def revolve(name, prof, seg=96, matname='Wood', closed_ends=False):
    """prof: (radius, unity_y) points; a solid of revolution about the vertical axis."""
    bm = bmesh.new(); rows = []
    for (r, y) in prof:
        rows.append([bm.verts.new(U(math.cos(2 * math.pi * j / seg) * r, y, math.sin(2 * math.pi * j / seg) * r)) for j in range(seg)])
    for i in range(len(rows) - 1):
        for j in range(seg):
            bm.faces.new((rows[i][j], rows[i][(j + 1) % seg], rows[i + 1][(j + 1) % seg], rows[i + 1][j]))
    if closed_ends:
        for row in (rows[0], rows[-1]):
            if row[0].co.xy.length > 1e-6:
                bmesh.ops.contextual_create(bm, geom=row)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return mesh_obj(name, bm, matname)

def tube(name, pts, r, matname, res=10):
    cu = bpy.data.curves.new(name, 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = r; cu.bevel_resolution = 3
    cu.use_fill_caps = True
    sp = cu.splines.new('POLY'); sp.points.add(len(pts) - 1)
    for i, p in enumerate(pts):
        q = U(*p); sp.points[i].co = (q.x, q.y, q.z, 1)
    o = new_obj(name, cu); o.data.materials.append(M(matname))
    return o

# ---------------------------------------------------------------- the table
def build_table():
    clear("PokerTable"); prop_materials()
    # rail: flat top under the kilim ring (y 0.942 from r 2.24 to 2.50), bullnose to r 2.60, apron underneath
    rail = [(2.20, 0.905), (2.22, 0.938), (2.24, 0.942), (2.50, 0.942), (2.545, 0.938), (2.58, 0.925), (2.60, 0.900),
            (2.60, 0.875), (2.585, 0.855), (2.55, 0.842), (2.52, 0.838), (2.50, 0.810), (2.48, 0.790), (2.40, 0.785),
            (2.20, 0.790), (2.20, 0.905)]
    revolve("Rail", rail, seg=160, matname='WoodDark')
    revolve("Inlay", [(2.505, 0.9405), (2.512, 0.9455), (2.520, 0.9405)], seg=160, matname='Gold')
    # under-top disc (hidden by the felt, closes the table from below)
    revolve("Underside", [(0.0, 0.80), (2.21, 0.80), (2.21, 0.86)], seg=96, matname='Wood')
    # pedestal: a turned column
    ped = [(0.62, 0.80), (0.62, 0.775), (0.40, 0.76), (0.30, 0.72), (0.34, 0.68), (0.42, 0.62), (0.44, 0.58),
           (0.40, 0.53), (0.28, 0.47), (0.24, 0.40), (0.25, 0.32), (0.30, 0.26), (0.38, 0.20), (0.48, 0.15),
           (0.58, 0.12)]
    revolve("Pedestal", ped, seg=64, matname='Wood')
    revolve("PedestalRing", [(0.36, 0.665), (0.395, 0.675), (0.36, 0.685)], seg=64, matname='Gold')
    plinth = [(0.58, 0.12), (0.95, 0.12), (1.02, 0.105), (1.05, 0.085), (1.05, 0.06), (1.10, 0.045), (1.12, 0.02),
              (1.12, 0.0), (0.0, 0.0)]
    revolve("Plinth", plinth, seg=96, matname='WoodDark')

# ---------------------------------------------------------------- the chair
def leg_profile(h, r0):
    return [(r0 * 0.75, 0.0), (r0, 0.03), (r0 * 0.80, 0.10), (r0 * 0.70, h * 0.45), (r0 * 1.05, h * 0.55),
            (r0 * 0.75, h * 0.65), (r0 * 0.85, h * 0.93), (r0 * 0.85, h)]

def build_chair():
    clear("Chair"); prop_materials()
    # seat: a round wooden seat with a rounded edge, and a cushion on it (seat top = 0.55 at the cushion: they sink into it a little)
    revolve("Seat", [(0.0, 0.440), (0.29, 0.440), (0.31, 0.450), (0.315, 0.465), (0.31, 0.480), (0.29, 0.485), (0.0, 0.485)],
            seg=64, matname='Wood')
    revolve("Cushion", [(0.0, 0.483), (0.275, 0.483), (0.29, 0.497), (0.292, 0.515), (0.278, 0.535), (0.22, 0.549), (0.0, 0.553)],
            seg=64, matname='Cushion')
    # four turned legs, splayed a little
    for k in range(4):
        a = math.radians(45 + 90 * k)
        top = Vector((math.cos(a) * 0.20, 0.445, math.sin(a) * 0.20)); foot = Vector((math.cos(a) * 0.27, 0.0, math.sin(a) * 0.27))
        leg = revolve("Leg%d" % k, leg_profile(0.40, 0.032), seg=20, matname='Wood')
        d = (top - foot); L = d.length
        for v in leg.data.vertices:                          # stretch to the length, then lean towards the foot
            co = Vector((-v.co.x, v.co.z, -v.co.y)); co.y *= L / 0.40
            v.co = co
        rot = Vector((0, 1, 0)).rotation_difference(d.normalized()).to_matrix().to_4x4()
        for v in leg.data.vertices:
            p = rot @ v.co + foot
            v.co = U(p.x, p.y, p.z)
        bm = bmesh.new(); bm.from_mesh(leg.data); face_out(bm); bm.to_mesh(leg.data); bm.free()
    # a ring of stretchers between the legs
    pts = []
    for k in range(5):
        a = math.radians(45 + 90 * k)
        pts.append((math.cos(a) * 0.235, 0.16, math.sin(a) * 0.235))
    tube("Stretcher", pts, 0.011, 'Wood')
    # a low back: two posts behind and a curved top rail, a slimmer middle rail, both meeting the posts
    for s in (-1, 1):
        tube("Post%d" % (s + 1), [(s * 0.20, 0.46, -0.215), (s * 0.215, 0.72, -0.25), (s * 0.225, 1.02, -0.27)], 0.019, 'Wood')
    def arc(y, px, pz, R, over=6.0, n=15):
        th = math.degrees(math.asin(px / R)) + over          # an arc through the two posts at (+-px, pz), a little beyond
        zc = pz + R * math.cos(math.radians(th - over))
        return [(math.sin(math.radians(-th + 2 * th * i / (n - 1))) * R, y,
                 zc - math.cos(math.radians(-th + 2 * th * i / (n - 1))) * R) for i in range(n)]
    tube("TopRail", arc(1.005, 0.225, -0.27, 0.32), 0.030, 'Wood')
    tube("MidRail", arc(0.81, 0.218, -0.256, 0.31, over=0.0), 0.014, 'Wood')
    tube("TopInlay", [(p[0], p[1] + 0.024, p[2]) for p in arc(1.005, 0.225, -0.27, 0.32, over=2.0)], 0.0045, 'Gold')

# ---------------------------------------------------------------- the tea glass
# A Turkish tea glass (ince belli), then the tea modelled inside it. Everything is in glass space: the origin is where the
# hand holds it (the waist). The tea follows the inner wall exactly; the game lowers its surface (TeaLiquid.cs).
GLASS_SCALE, GLASS_BASE = 1.3, -0.058
TULIP = [(0.0235, 0.004), (0.0262, 0.012), (0.0272, 0.022), (0.0262, 0.033), (0.0232, 0.045), (0.0203, 0.055),
         (0.0196, 0.062), (0.0207, 0.072), (0.0236, 0.084), (0.0268, 0.095), (0.0292, 0.102)]

def tulip_r(y):
    """Radius of the outer wall at height y (unscaled): a smooth curve through TULIP."""
    P = TULIP
    if y <= P[0][1]: return P[0][0]
    if y >= P[-1][1]: return P[-1][0]
    i = next(k for k in range(len(P) - 1) if P[k][1] <= y <= P[k + 1][1])
    p0, p1, p2, p3 = P[max(0, i - 1)], P[i], P[i + 1], P[min(len(P) - 1, i + 2)]
    d = p2[1] - p1[1]; t = (y - p1[1]) / d
    m1 = (p2[0] - p0[0]) / max(1e-6, p2[1] - p0[1]) * d; m2 = (p3[0] - p1[0]) / max(1e-6, p3[1] - p1[1]) * d
    return (2*t**3 - 3*t**2 + 1) * p1[0] + (t**3 - 2*t**2 + t) * m1 + (-2*t**3 + 3*t**2) * p2[0] + (t**3 - t**2) * m2

def build_teaglass():
    clear("TeaGlass"); prop_materials()
    S = GLASS_SCALE; wall, floor, top, n = 0.0014, 0.009, 0.102, 44
    G = lambda r, y: (r * S, y * S + GLASS_BASE)
    ys = [0.004 + (top - 0.004) * i / n for i in range(n + 1)]
    yi = [floor + (top - floor) * i / n for i in range(n + 1)]
    outer = [G(0.0, 0.0), G(0.0215, 0.0), G(0.0229, 0.0016)] + [G(tulip_r(y), y) for y in ys]
    inner = [G(tulip_r(y) - wall, y) for y in reversed(yi)] + [G(0.016, floor - 0.0006), G(0.0, floor - 0.0010)]
    lip = [G(TULIP[-1][0] - wall / 2, top + 0.0007)]
    revolve("Glass", outer + lip + inner, seg=64, matname='Glass')
    # a thin gilded line round the rim
    r, y = TULIP[-1][0] - wall / 2, top + 0.0007
    revolve("Rim", [G(r + 0.0011, y - 0.0004), G(r + 0.0006, y + 0.0008), G(r - 0.0006, y + 0.0008), G(r - 0.0011, y - 0.0004)],
            seg=64, matname='Gold')
    # the tea: wall and floor are one piece, the surface is a separate disc (a sharp edge between them)
    full, gap, m = 0.090, 0.0003, 36
    yt = [floor + (full - floor) * i / m for i in range(m + 1)]
    R = lambda y: tulip_r(y) - wall - gap
    revolve("TeaBody", [G(0.0, floor), G(R(floor) * 0.6, floor)] + [G(R(y), y) for y in yt], seg=48, matname='Tea')
    disc = revolve("TeaTop", [G(0.0, full)] + [G(R(full) * k / 6, full) for k in range(1, 7)], seg=48, matname='Tea')
    if sum(p.normal.z for p in disc.data.polygons) < 0: disc.data.flip_normals()

def build_saucer():
    """A white porcelain saucer with a gold rim and a thin red line; it stands on y = 0."""
    clear("Saucer"); prop_materials()
    mat('Porcelain', (0.93, 0.92, 0.89), 0.2); mat('RedLine', (0.60, 0.06, 0.07), 0.4)
    revolve("Plate", [(0.0, 0.0), (0.030, 0.0), (0.034, 0.002), (0.060, 0.010), (0.072, 0.0155), (0.0725, 0.017), (0.071, 0.0175),
                      (0.058, 0.0125), (0.036, 0.0055), (0.030, 0.0045), (0.0, 0.0045)], seg=72, matname='Porcelain')
    revolve("PlateRim", [(0.0728, 0.0162), (0.0724, 0.0182), (0.0704, 0.0180), (0.0706, 0.0168)], seg=72, matname='Gold')
    revolve("PlateLine", [(0.0606, 0.0138), (0.0600, 0.0145), (0.0586, 0.0138), (0.0592, 0.0132)], seg=72, matname='RedLine')

def build_props():
    build_table(); build_chair(); build_teaglass(); build_saucer()

def export_prop(name, budget=None, separate=None):
    """One FBX: `separate` maps a part name to the objects that form it; everything else is one mesh."""
    separate = separate or {}; apart = set(x for m in separate.values() for x in m)
    path = os.path.join(PROPS_DIR, name + ".fbx")
    src = bpy.data.collections[name]
    show_collection(name)
    ex = bpy.data.collections.get("_Export") or bpy.data.collections.new("_Export")
    if ex.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(ex)
    show_collection(ex.name)
    for o in list(ex.objects): bpy.data.objects.remove(o, do_unlink=True)
    objs = list(src.all_objects)
    original = {}
    for o in list(bpy.data.objects):
        original[o] = o.name; o.name = o.name + "__src"
    try:
        root = bpy.data.objects.new(name, None); ex.objects.link(root)
        meshes = [_baked(o, o.matrix_world.copy(), budget) for o in objs
                  if o.type in ('MESH', 'CURVE') and base_name(original[o]) not in apart]
        part = _join(name + "Mesh", meshes, ex); part.parent = root
        for part_name, members in separate.items():
            sp = _join(part_name, [_baked(o, o.matrix_world.copy(), budget) for o in objs if base_name(original[o]) in members], ex)
            sp.parent = root
        for o in bpy.context.selected_objects: o.select_set(False)
        for o in ex.objects: o.select_set(True)
        bpy.context.view_layer.objects.active = root
        os.makedirs(PROPS_DIR, exist_ok=True)
        bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'EMPTY', 'MESH'},
                                 apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True,
                                 axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', add_leaf_bones=False,
                                 bake_anim=False, path_mode='STRIP')
        n = tris(part)
    finally:
        for o in list(ex.objects):
            d = o.data; bpy.data.objects.remove(o, do_unlink=True)
            if d: bpy.data.meshes.remove(d)
        for o, nm in original.items(): o.name = nm
    return n

def export_props():
    return {"PokerTable": export_prop("PokerTable"), "Chair": export_prop("Chair"), "Saucer": export_prop("Saucer"),
            "TeaGlass": export_prop("TeaGlass", separate={"Tea": ("TeaBody", "TeaTop")})}
