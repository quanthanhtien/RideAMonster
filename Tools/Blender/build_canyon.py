"""Build the Ride-a-Dino canyon in Blender and export it as FBX sections for Unity.

Run inside Blender:  exec(open(r"D:/dev/Game/unity/RideADino_New/Tools/Blender/build_canyon.py").read())
Then call build(first, count) to export sections [first, first+count) of SECTION_LEN metres.

The centreline matches Assets/_Game/Scripts/World/TrackCurve.cs exactly, so gameplay (pets/rider)
follows the geometry. Coordinates are built in Unity space (x right, y up, z forward) and converted
to Blender space as (x, z, y) -> (bx=-x... see to_b) before export.

Each section is one object with three material slots: Ground, Cliff, Lip.
Cliffs get a bevel (rounded grass lips) and a noise displacement so the walls look sculpted,
not like stacked boxes.
"""
import bpy, bmesh, math, os, random, json
from mathutils import Vector, noise

OUT_DIR = r"D:/dev/Game/unity/RideADino_New/Assets/_Game/Art/Canyon"
TRACK_START = 36.0   # = MapGenerator.TrackStartZ
SECTION_LEN = 100.0
STEP = 2.0
HALF_W = 32.0
TIERS = 3
TERRACE = 10.0
LIP_OVER = 1.2
LIP_THICK = 2.4
PLATEAU = 140.0
TIER_H = [9.0, 19.0, 30.0]
ZONE_LEN = 500.0
STYLES = json.load(open(r"D:/dev/Game/unity/RideADino_New/Tools/Blender/zone_styles.json", encoding="utf8"))["zones"]
BLEND = 60.0
A1, L1 = 46.0, 560.0
A2, L2, P2 = 15.0, 250.0, 1.3


def smoothstep(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def center_x(z):
    if z <= TRACK_START:
        return 0.0
    d = z - TRACK_START
    ramp = smoothstep(0.0, 1.0, d / 160.0)
    return ramp * (A1 * math.sin(d / L1 * math.pi * 2) + A2 * (math.sin(d / L2 * math.pi * 2 + P2) - math.sin(P2)))


def style_at(z):
    """Zone shape at z, blended over the first BLEND metres of each zone (no seams between zones)."""
    d = max(0.0, z - TRACK_START)
    zi = min(len(STYLES) - 1, int(d // ZONE_LEN))
    cur = STYLES[zi]
    if zi == 0:
        return cur
    t = smoothstep(0.0, 1.0, (d - zi * ZONE_LEN) / BLEND)
    prev = STYLES[zi - 1]
    out = {}
    for key in ("terrace", "lean", "noise", "lip", "over"):
        out[key] = prev[key] + (cur[key] - prev[key]) * t
    out["tiers"] = [prev["tiers"][i] + (cur["tiers"][i] - prev["tiers"][i]) * t for i in range(3)]
    return out


def tier_top(k, z, side):
    st = style_at(z)
    wob = math.sin(z / 41.0 + k * 1.9 + side * 0.7) * 1.6 + math.sin(z / 113.0 + k * 0.6 + side * 2.1) * 2.2
    return st["tiers"][k] + wob + st["lip"]


def tier_u(k, z):
    return HALF_W + k * style_at(z)["terrace"]


def to_b(x, y, z):
    # Unity (x right, y up, z fwd, left-handed) -> Blender (x right, y fwd, z up, right-handed).
    # FBX export with axis_forward='Y', axis_up='Z' and the importer's handedness flip maps it back.
    return Vector((-x, -z, y))


def strip(bm, mat_index, line_a, line_b, face_dir):
    """Quad strip between two polylines (lists of Unity-space points); wound to face face_dir (Unity space)."""
    va = [bm.verts.new(to_b(*p)) for p in line_a]
    vb = [bm.verts.new(to_b(*p)) for p in line_b]
    fd = to_b(*face_dir)
    for i in range(len(va) - 1):
        quad = [va[i], vb[i], vb[i + 1], va[i + 1]]
        e1 = quad[1].co - quad[0].co
        e2 = quad[3].co - quad[0].co
        n = e1.cross(e2)
        if n.dot(fd) < 0:
            quad.reverse()
        f = bm.faces.new(quad)
        f.material_index = mat_index
        f.smooth = True



ABYSS = -70.0
EDGE_W = 2.5          # floor beyond HALF_W on an open (abyss) side
CURB_H = 0.9


def section_kind(index):
    if index <= 0:
        return "C"
    z = TRACK_START + index * SECTION_LEN + 1.0
    d = z - TRACK_START
    zi = min(len(STYLES) - 1, int(d // ZONE_LEN))
    secs = STYLES[zi].get("sections", ["C"] * 5)
    return secs[min(len(secs) - 1, int((d - zi * ZONE_LEN) // SECTION_LEN))]


def walled(index, s):
    k = section_kind(index)
    if k == "O":
        return False
    if k == "L" and s < 0:
        return False
    if k == "R" and s > 0:
        return False
    return True


def bump(z, u):
    """Gentle rolling floor, flat near the cliff base / edge so the walls sit cleanly."""
    st = STYLES[min(len(STYLES) - 1, int(max(0.0, z - TRACK_START) // ZONE_LEN))]
    amp = st.get("bumps", 0.8)
    fade = 1.0 - smoothstep(HALF_W - 7.0, HALF_W - 1.0, abs(u))
    ramp = smoothstep(TRACK_START, TRACK_START + 30.0, z)
    return amp * fade * ramp * (0.6 * math.sin(z / 23.0 + u / 17.0) + 0.4 * math.sin(z / 61.0 - u / 29.0 + 1.7))


def add_box(bm, mat_index, center, size, yaw=0.0):
    """Axis box in Unity space (center x,y,z / size x,y,z), optional yaw in degrees."""
    cx, cy, cz = center
    sx, sy, sz = size[0] / 2, size[1] / 2, size[2] / 2
    ca, sa = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
    def P(x, y, z):
        rx, rz = x * ca - z * sa, x * sa + z * ca
        return bm.verts.new(to_b(cx + rx, cy + y, cz + rz))
    v = [P(-sx, -sy, -sz), P(sx, -sy, -sz), P(sx, -sy, sz), P(-sx, -sy, sz),
         P(-sx, sy, -sz), P(sx, sy, -sz), P(sx, sy, sz), P(-sx, sy, sz)]
    faces = [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]
    centre_b = to_b(cx, cy, cz)
    for f in faces:
        q = [v[i] for i in f]
        n = (q[1].co - q[0].co).cross(q[3].co - q[0].co)
        mid = sum((x.co for x in q), Vector()) / 4
        if n.dot(mid - centre_b) < 0:
            q.reverse()
        face = bm.faces.new(q)
        face.material_index = mat_index
        face.smooth = False



def add_landmark(bm, rnd, kind, base_x, base_y, z, scale):
    """Distant blocky scenery like the reference: stepped mesas, tapering spires, stepped volcanoes, floating isles."""
    if kind == "mesa":
        w = rnd.uniform(24, 46) * scale
        h = rnd.uniform(26, 55) * scale
        steps = rnd.randint(2, 3)
        y = base_y
        for i in range(steps):
            sh = h / steps
            add_box(bm, 3, (base_x, y + sh / 2, z), (w, sh, w * rnd.uniform(0.7, 1.2)), rnd.uniform(-15, 15))
            y += sh
            w *= rnd.uniform(0.62, 0.8)
        add_box(bm, 2, (base_x, y + 0.7, z), (w / 0.7 * 0.95, 1.4, w / 0.7 * 0.9), 0)
    elif kind == "spire":
        w = rnd.uniform(9, 16) * scale
        y = base_y
        for i in range(rnd.randint(4, 6)):
            sh = rnd.uniform(9, 15) * scale
            add_box(bm, 3, (base_x + rnd.uniform(-1, 1), y + sh / 2, z + rnd.uniform(-1, 1)), (w, sh, w), rnd.uniform(-30, 30))
            y += sh
            w *= 0.74
        add_box(bm, 2, (base_x, y + w * 0.5, z), (w, w, w), 45)
    elif kind == "volcano":
        w = rnd.uniform(50, 80) * scale
        y = base_y
        for i in range(5):
            sh = rnd.uniform(7, 10) * scale
            add_box(bm, 3, (base_x, y + sh / 2, z), (w, sh, w), i * 9)
            y += sh
            w *= 0.72
        add_box(bm, 2, (base_x, y + 0.5, z), (w * 0.8, 1.0, w * 0.8), 0)   # glowing crater rim uses the lip colour
    else:  # floating
        for i in range(rnd.randint(2, 4)):
            w = rnd.uniform(10, 26) * scale
            h = rnd.uniform(6, 14)
            y = base_y + rnd.uniform(10, 60)
            add_box(bm, 3, (base_x + rnd.uniform(-25, 25), y - h / 2, z + rnd.uniform(-25, 25)), (w, h, w), rnd.uniform(0, 90))
            add_box(bm, 2, (base_x, y + 0.6, z), (w * 0.9, 1.2, w * 0.9), 0)


def ensure_mat(name, color):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.diffuse_color = color
    return m


def build_section(index):
    z0 = TRACK_START + index * SECTION_LEN
    z1 = z0 + SECTION_LEN
    zs = []
    z = z0
    while z < z1 - 1e-3:
        zs.append(z)
        z += STEP
    zs.append(z1 + 0.05)

    def line(side, uv):
        out = []
        for zz in zs:
            u, v = uv(zz)
            out.append((center_x(zz) + side * u, v, zz))
        return out

    bm = bmesh.new()
    rnd = random.Random(1000 + index)
    # rolling floor: a grid across the track so it can undulate
    uL = -(HALF_W + (0.6 if walled(index, -1) else EDGE_W))
    uR = HALF_W + (0.6 if walled(index, 1) else EDGE_W)
    cols = [uL]
    u = math.ceil(uL / 4.0) * 4.0
    while u < uR - 0.01:
        if u > uL + 0.01:
            cols.append(u)
        u += 4.0
    cols.append(uR)
    for a, b in zip(cols[:-1], cols[1:]):
        strip(bm, 0,
              [(center_x(zz) + a, bump(zz, a), zz) for zz in zs],
              [(center_x(zz) + b, bump(zz, b), zz) for zz in zs], (0, 1, 0))
    for s in (-1, 1):
        if not walled(index, s):
            # open side: green curb, then a sheer drop into the misty abyss
            e = HALF_W + EDGE_W
            strip(bm, 2, line(s, lambda zz: (e, 0.0)), line(s, lambda zz: (e, CURB_H)), (-s, 0, 0))
            strip(bm, 2, line(s, lambda zz: (e, CURB_H)), line(s, lambda zz: (e + 1.6, CURB_H)), (0, 1, 0))
            for r in range(4):
                y0 = CURB_H + (ABYSS - CURB_H) * r / 4
                y1 = CURB_H + (ABYSS - CURB_H) * (r + 1) / 4
                ua, ub = e + 1.6 + r * 0.8, e + 1.6 + (r + 1) * 0.8   # cliff flares out slightly as it drops
                strip(bm, 1, line(s, lambda zz, y=y0, uu=ua: (uu, y)), line(s, lambda zz, y=y1, uu=ub: (uu, y)), (s, 0, 0))
            # floating lego islands in the abyss
            for _ in range(max(1, STYLES[min(len(STYLES) - 1, int(max(0, z0 - TRACK_START) // ZONE_LEN))].get("blocks", 6) // 3)):
                zz = z0 + rnd.uniform(5, SECTION_LEN - 5)
                uu = rnd.uniform(45, 150)
                w = rnd.uniform(6, 18)
                h = rnd.uniform(4, 14)
                top = rnd.uniform(-25, 12)
                cxw = center_x(zz) + s * uu
                add_box(bm, 3, (cxw, top - h / 2, zz), (w, h, w * rnd.uniform(0.7, 1.3)), rnd.uniform(-20, 20))
                add_box(bm, 2, (cxw, top + 0.6, zz), (w + 1.0, 1.2, w * 1.05 + 1.0), 0)
            continue
        for k in range(TIERS):
            u = (lambda zz, k=k: tier_u(k, zz))
            lean = (lambda zz: style_at(zz)["lean"])
            over = (lambda zz: style_at(zz)["over"])
            base = (lambda zz, k=k, s=s: 0.0 if k == 0 else tier_top(k - 1, zz, s))
            lip_b = (lambda zz, k=k, s=s: tier_top(k, zz, s) - style_at(zz)["lip"])
            lip_t = (lambda zz, k=k, s=s: tier_top(k, zz, s))
            # cliff face: split in rows so the displacement has something to bend
            rows = 3
            for r in range(rows):
                f0, f1 = r / rows, (r + 1) / rows
                strip(bm, 1,
                      line(s, lambda zz, f=f0, u=u, base=base, lip_b=lip_b: (u(zz) + lean(zz) * f, base(zz) - 0.05 + (lip_b(zz) - base(zz) + 0.05) * f)),
                      line(s, lambda zz, f=f1, u=u, base=base, lip_b=lip_b: (u(zz) + lean(zz) * f, base(zz) - 0.05 + (lip_b(zz) - base(zz) + 0.05) * f)),
                      (-s, 0, 0))
            # lip: underside, front, top / terrace floor up to the next cliff
            strip(bm, 2, line(s, lambda zz, u=u, lip_b=lip_b: (u(zz) + lean(zz), lip_b(zz))), line(s, lambda zz, u=u, lip_b=lip_b: (u(zz) - over(zz), lip_b(zz))), (0, -1, 0))
            strip(bm, 2, line(s, lambda zz, u=u, lip_b=lip_b: (u(zz) - over(zz), lip_b(zz))), line(s, lambda zz, u=u, lip_t=lip_t: (u(zz) - over(zz), lip_t(zz))), (-s, 0, 0))
            if k < TIERS - 1:
                u_next = (lambda zz, k=k: tier_u(k + 1, zz) + 0.2)
            else:
                u_next = (lambda zz, k=k: tier_u(k, zz) + PLATEAU)
            strip(bm, 2, line(s, lambda zz, u=u, lip_t=lip_t: (u(zz) - over(zz), lip_t(zz))), line(s, lambda zz, un=u_next, lip_t=lip_t: (un(zz), lip_t(zz))), (0, 1, 0))

    # big lego blocks: half-buried along the canyon floor edges and sitting on terraces
    nblocks = STYLES[min(len(STYLES) - 1, int(max(0, z0 - TRACK_START) // ZONE_LEN))].get("blocks", 6)
    for _ in range(nblocks):
        s = rnd.choice((-1, 1))
        zz = z0 + rnd.uniform(3, SECTION_LEN - 3)
        size = rnd.uniform(2.0, 5.5)
        if walled(index, s) and rnd.random() < 0.45:
            k = rnd.randrange(TIERS)
            uu = tier_u(k, zz) + rnd.uniform(1.5, max(2.0, style_at(zz)["terrace"] - 2.5))
            y = tier_top(k, zz, s)
        else:
            uu = rnd.uniform(HALF_W - 6.0, HALF_W - 1.5)
            y = 0.0
        cx_ = center_x(zz) + s * uu
        add_box(bm, 3, (cx_, y + size * 0.4, zz), (size, size, size * rnd.uniform(0.8, 1.4)), rnd.uniform(-25, 25))
        if rnd.random() < 0.5:   # a smaller block stacked on top, like the reference
            s2 = size * rnd.uniform(0.4, 0.65)
            add_box(bm, 2 if rnd.random() < 0.5 else 3, (cx_ + rnd.uniform(-0.5, 0.5), y + size * 0.9 + s2 * 0.5, zz + rnd.uniform(-0.5, 0.5)), (s2, s2, s2), rnd.uniform(-30, 30))

    # distant landmarks for this zone, beyond the plateau / out in the abyss (one or two per side)
    zone_st = STYLES[min(len(STYLES) - 1, int(max(0, z0 - TRACK_START) // ZONE_LEN))]
    if index > 0:
        for s in (-1, 1):
            for _ in range(rnd.randint(1, 2)):
                zz = z0 + rnd.uniform(10, SECTION_LEN - 10)
                if walled(index, s):
                    uu = tier_u(TIERS - 1, zz) + rnd.uniform(40, 110)
                    by = tier_top(TIERS - 1, zz, s) - 2.0
                else:
                    uu = rnd.uniform(120, 230)
                    by = ABYSS + rnd.uniform(0, 30)
                add_landmark(bm, rnd, zone_st.get("landmark", "mesa"), center_x(zz) + s * uu, by, zz, rnd.uniform(0.8, 1.3))

    # caps where a cliff side starts/ends next to an open (abyss) section, so nothing looks hollow
    for s in (-1, 1):
        if not walled(index, s):
            continue
        for zc, nb, face_z in ((z0, index - 1, -1), (z1, index + 1, 1)):
            if nb < 0 or walled(nb, s):
                continue
            for k in range(TIERS):
                u0 = HALF_W if k == 0 else tier_u(k, zc) - style_at(zc)["over"]
                u1 = tier_u(k + 1, zc) + 0.2 if k < TIERS - 1 else tier_u(k, zc) + PLATEAU
                top = tier_top(k, zc, s)
                cxx = center_x(zc)
                strip(bm, 1, [(cxx + s * u0, top, zc), (cxx + s * u1, top, zc)], [(cxx + s * u0, ABYSS, zc), (cxx + s * u1, ABYSS, zc)], (0, 0, face_z))

    if index == 0:
        # close the canyon mouth seen from the home plaza: a cliff wall under every terrace / plateau
        zc = z0
        for s in (-1, 1):
            for k in range(TIERS):
                u0 = tier_u(k, zc) - style_at(zc)["over"]
                u1 = tier_u(k + 1, zc) + 0.2 if k < TIERS - 1 else tier_u(k, zc) + PLATEAU
                top = tier_top(k, zc, s)
                cx = center_x(zc)
                a = [(cx + s * u0, top, zc), (cx + s * u1, top, zc)]
                b = [(cx + s * u0, -0.5, zc), (cx + s * u1, -0.5, zc)]
                strip(bm, 1, a, b, (0, 0, -1))

    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.001)
    # sculpt the cliff faces with low-frequency noise (pushed outward/inward only, keeps lips readable)
    for f in bm.faces:
        if f.material_index != 1:
            continue
        for v in f.verts:
            if v.tag:
                continue
            v.tag = True
            p = v.co.copy()
            ux, uz = -p.x, -p.y                     # back to Unity space
            side = 1.0 if ux > center_x(uz) else -1.0
            amt = noise.noise(Vector((p.x * 0.07, p.y * 0.07, p.z * 0.11))) * style_at(uz)["noise"]
            v.co.x += -side * amt                   # bulge in/out along the wall's lateral axis
    for v in bm.verts:
        v.tag = False

    me = bpy.data.meshes.new(f"Canyon_{index:03d}")
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(f"Canyon_{index:03d}", me)
    bpy.context.scene.collection.objects.link(obj)
    for name, col in (("Ground", (0.6, 0.9, 0.3, 1)), ("Cliff", (0.85, 0.88, 0.9, 1)), ("Lip", (0.45, 0.85, 0.2, 1)), ("Block", (0.8, 0.82, 0.84, 1))):
        me.materials.append(ensure_mat(name, col))
    # rounded edges on lips / cliff tops
    bev = obj.modifiers.new("Bevel", "BEVEL")
    bev.width = 0.35
    bev.segments = 3
    bev.limit_method = 'ANGLE'
    bev.angle_limit = math.radians(50)
    bev.harden_normals = False
    ws = obj.modifiers.new("WeightedNormal", "WEIGHTED_NORMAL")
    ws.keep_sharp = True
    return obj


def export(obj, path):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
                             axis_forward='Y', axis_up='Z', use_mesh_modifiers=True, mesh_smooth_type='FACE',
                             bake_space_transform=True, object_types={'MESH'}, add_leaf_bones=False)


def build(first=0, count=1, keep=False):
    os.makedirs(OUT_DIR, exist_ok=True)
    done = []
    for i in range(first, first + count):
        obj = build_section(i)
        export(obj, os.path.join(OUT_DIR, f"Canyon_{i:03d}.fbx"))
        done.append(obj.name)
        if not keep:
            me = obj.data
            bpy.data.objects.remove(obj)
            bpy.data.meshes.remove(me)
    return done
