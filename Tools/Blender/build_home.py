"""
Home bowl around the ranch plaza and the START ZONE (Blender, headless):
a terraced height field (white cliffs, green tops) with wavy tier edges, bumpy tops, rock outcrops and lego blocks,
like the original's spawn area. The plaza floor and the START ZONE corridor stay flat (the Unity checker ground).

Run: blender --background --factory-startup --python Tools/Blender/build_home.py
Output: Assets/_Game/Art/Canyon/Home_Bowl.fbx  (materials: Cliff, Lip, Block)
Coordinates are Unity space (x right, y up, z towards the track). Must match MapGenerator.HomeZMin/HomeZMax/HomeHalfX.
"""
import math, os, random
import bpy, bmesh
from mathutils import Vector

OUT = r"D:/dev/Game/unity/RideADino_New/Assets/_Game/Art/Canyon/Home_Bowl.fbx"
HOME_ZMIN, HOME_ZMAX, HOME_HALF_X = -45.0, 22.0, 95.0
PAD_HALF_X, TRACK_START = 28.0, 36.0
X0, X1, Z0, Z1, CELL = -150.0, 150.0, -110.0, 38.0, 1.0
TIERS = [0.0, 6.0, 13.0, 21.0, 30.0, 40.0]
TIER_W = 9.0


def to_b(x, y, z):
    return Vector((-x, -z, y))


def noise(x, z, s=1.0):
    return (math.sin(x * 0.11 * s + 1.3) * math.cos(z * 0.09 * s - 0.7) * 0.6
            + math.sin(x * 0.031 * s - z * 0.047 * s + 2.1) * 0.9
            + math.sin(x * 0.23 * s + z * 0.19 * s) * 0.25)


def dist_out(x, z):
    """Distance outside the walkable area: plaza rectangle + START ZONE corridor (0 inside)."""
    dx = max(abs(x) - HOME_HALF_X, 0.0)
    dz = max(HOME_ZMIN - z, z - HOME_ZMAX, 0.0)
    d_plaza = math.hypot(dx, dz)
    cdx = max(abs(x) - PAD_HALF_X, 0.0)
    cdz = max(HOME_ZMAX - 4.0 - z, 0.0)
    d_corr = math.hypot(cdx, cdz)
    return min(d_plaza, d_corr)


def height(x, z):
    d = dist_out(x, z)
    if d <= 0.0:
        return 0.0
    # wavy tier edges: the distance is warped by noise, then quantised into tiers
    dd = d + noise(x, z) * 3.2 + 1.0
    k = int(max(0.0, dd) // TIER_W) + 1
    k = min(k, len(TIERS) - 1)
    if dd < 1.5:
        k = 0 if d < 1.0 else 1
    h = TIERS[k]
    if k > 0:
        h += 0.9 * noise(x * 2.3, z * 2.1, 1.7) + 0.5 * math.sin(x * 0.7) * math.sin(z * 0.6)   # bumpy terrace tops
    return max(0.0, h)


def ensure_mat(name, color):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.diffuse_color = color
    return m


def add_box(bm, mi, center, size, yaw=0.0):
    cx, cy, cz = center
    sx, sy, sz = size[0] / 2, size[1] / 2, size[2] / 2
    ca, sa = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
    def P(x, y, z):
        rx, rz = x * ca - z * sa, x * sa + z * ca
        return bm.verts.new(to_b(cx + rx, cy + y, cz + rz))
    v = [P(-sx, -sy, -sz), P(sx, -sy, -sz), P(sx, -sy, sz), P(-sx, -sy, sz),
         P(-sx, sy, -sz), P(sx, sy, -sz), P(sx, sy, sz), P(-sx, sy, sz)]
    centre = to_b(cx, cy, cz)
    for f in [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]:
        q = [v[i] for i in f]
        n = (q[1].co - q[0].co).cross(q[3].co - q[0].co)
        mid = sum((x.co for x in q), Vector()) / 4
        if n.dot(mid - centre) < 0:
            q.reverse()
        face = bm.faces.new(q)
        face.material_index = mi


def build():
    me = bpy.data.meshes.new("Home_Bowl")
    bm = bmesh.new()
    nx = int((X1 - X0) / CELL) + 1
    nz = int((Z1 - Z0) / CELL) + 1
    H = [[height(X0 + i * CELL, Z0 + j * CELL) for j in range(nz)] for i in range(nx)]
    verts = {}
    def V(i, j):
        key = (i, j)
        if key not in verts:
            verts[key] = bm.verts.new(to_b(X0 + i * CELL, H[i][j], Z0 + j * CELL))
        return verts[key]
    for i in range(nx - 1):
        for j in range(nz - 1):
            hs = (H[i][j], H[i + 1][j], H[i + 1][j + 1], H[i][j + 1])
            if max(hs) <= 0.01:
                continue   # plaza / corridor floor: Unity's checker ground is used there
            q = [V(i, j), V(i + 1, j), V(i + 1, j + 1), V(i, j + 1)]
            n = (q[1].co - q[0].co).cross(q[3].co - q[0].co)
            if n.z < 0:
                q.reverse()
            f = bm.faces.new(q)
            f.material_index = 0 if (max(hs) - min(hs)) > 1.6 else 1   # steep = cliff, flat = green top

    # outcrops: stacked blocks leaning out of the lowest cliff, and lego blocks / boulders on the terraces
    rnd = random.Random(7)
    for _ in range(420):
        x = rnd.uniform(X0 + 4, X1 - 4)
        z = rnd.uniform(Z0 + 4, Z1 - 2)
        d = dist_out(x, z)
        if d < 2.0:
            continue
        h = height(x, z)
        if h <= 0.5:
            continue
        r = rnd.random()
        yaw = rnd.uniform(0, 90)
        if r < 0.45:     # lego block (stud-sized chunks)
            s = rnd.choice([2.0, 3.0, 4.0])
            add_box(bm, 2, (x, h + s * 0.35, z), (s * rnd.uniform(1, 2), s * 0.7, s), yaw)
        elif r < 0.75:   # stacked boulder
            s = rnd.uniform(2.5, 5.0)
            add_box(bm, 0, (x, h + s * 0.4, z), (s, s * 0.8, s * 0.9), yaw)
            add_box(bm, 0, (x + 0.4, h + s * 1.05, z - 0.3), (s * 0.6, s * 0.5, s * 0.6), yaw + 20)
        else:            # small green mound
            s = rnd.uniform(3, 6)
            add_box(bm, 1, (x, h + 0.4, z), (s, 0.8, s * 0.8), yaw)

    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new("Home_Bowl", me)
    bpy.context.scene.collection.objects.link(obj)
    for name, col in (("Cliff", (0.85, 0.88, 0.9, 1)), ("Lip", (0.45, 0.85, 0.2, 1)), ("Block", (0.8, 0.82, 0.84, 1))):
        me.materials.append(ensure_mat(name, col))
    bev = obj.modifiers.new("Bevel", "BEVEL")
    bev.width = 0.25
    bev.segments = 2
    bev.limit_method = 'ANGLE'
    bev.angle_limit = math.radians(55)
    return obj


def export(obj):
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
                             axis_forward='Y', axis_up='Z', use_mesh_modifiers=True, mesh_smooth_type='FACE',
                             bake_space_transform=True, object_types={'MESH'}, add_leaf_bones=False)


for o in list(bpy.data.objects):
    bpy.data.objects.remove(o)
o = build()
export(o)
print("HOME BOWL", len(o.data.polygons), "faces")
