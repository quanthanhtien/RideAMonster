"""Daylight setup (spec 4.0): cameras, sun + rim lights, studio ground and checkerboard turf. Everything lives
in the helpers collection, never under the monster root.

Angles: azimuth 0 = in front of the monster (-Y), positive = towards the monster's left (+X);
elevation = degrees above the horizon. Every view in style_config render.views is a perspective camera
{azimuth_deg, elevation_deg, lens_mm, backdrop, margin}; its distance is chosen so the monster's bounding
sphere fits with that margin:
- three_quarter 35/20/50 mm (studio), gameplay_view 30/42/45 mm over the turf, front / side 85 mm.
(Legacy: a view given as an [x, y, z] list is an orthographic camera at a shared ortho scale.)
Lights: SUN (energy, angle) and AREA (power, scaled with distance) from style_config "lights"; the sky fill
comes from the world (render_builder). check_framing() projects the bounding box into each camera."""
import math

import bmesh
import bpy
from bpy_extras.object_utils import world_to_camera_view
from mathutils import Vector

from material_builder import srgb_to_linear


def monster_bounds(root):
    pts = []
    for ob in [root] + list(root.children_recursive):
        if ob.type == 'MESH' and not ob.hide_render:
            pts += [ob.matrix_world @ Vector(c) for c in ob.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return lo, hi, pts


def direction(azimuth_deg, elevation_deg):
    a, e = math.radians(azimuth_deg), math.radians(elevation_deg)
    return Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))


def _helper(name, kind, helpers, light_type='AREA'):
    ob = bpy.data.objects.get(name)
    if ob is not None and ((kind == "cam" and ob.type != 'CAMERA') or (kind == "light" and ob.type != 'LIGHT')):
        bpy.data.objects.remove(ob, do_unlink=True); ob = None
    if ob is None:
        data = bpy.data.cameras.new(name) if kind == "cam" else bpy.data.lights.new(name, light_type)
        ob = bpy.data.objects.new(name, data)
    if ob.name not in helpers.objects:
        for c in list(ob.users_collection): c.objects.unlink(ob)
        helpers.objects.link(ob)
    ob["cmg_helper"] = True
    return ob


def _aim(ob, target):
    ob.rotation_euler = (target - ob.location).to_track_quat('-Z', 'Y').to_euler()


def _ground_obj(name, helpers, size):
    ob = bpy.data.objects.get(name)
    if ob is None:
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
        me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new(name, me)
    if ob.name not in helpers.objects:
        for c in list(ob.users_collection): c.objects.unlink(ob)
        helpers.objects.link(ob)
    ob.scale = (size, size, 0.02); ob.location = (0, 0, -0.01)
    ob["cmg_helper"] = True
    return ob


def build_ground(helpers, style, monster_id, size):
    """Studio floor whose top is Z = 0 (shadow catcher in Cycles, soft light floor in EEVEE)."""
    ob = _ground_obj(f"CMG_Ground_{monster_id}", helpers, size)
    m = bpy.data.materials.get("CMG_GroundMat") or bpy.data.materials.new("CMG_GroundMat"); m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    pv = style.get("preview", {})
    b.inputs["Base Color"].default_value = srgb_to_linear(pv.get("studio_ground", pv.get("background", "#A8C8F0")))
    b.inputs["Roughness"].default_value = 1.0
    ob.data.materials.clear(); ob.data.materials.append(m)
    try: ob.is_shadow_catcher = True
    except AttributeError: pass
    return ob


def build_turf(helpers, style, monster_id, size):
    """Bright green checkerboard game floor (spec 4.0 gameplay_view), tiles in world metres, top at Z = 0."""
    pv = style.get("preview", {})
    ob = _ground_obj(f"CMG_Turf_{monster_id}", helpers, size)
    m = bpy.data.materials.get("CMG_TurfMat") or bpy.data.materials.new("CMG_TurfMat"); m.use_nodes = True
    nt = m.node_tree
    for n in [n for n in nt.nodes if n.type not in ("BSDF_PRINCIPLED", "OUTPUT_MATERIAL")]: nt.nodes.remove(n)
    b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    geo = nt.nodes.new("ShaderNodeNewGeometry"); chk = nt.nodes.new("ShaderNodeTexChecker")
    c1, c2 = pv.get("turf_colors", ["#6CE026", "#5AC81E"])
    chk.inputs["Color1"].default_value = srgb_to_linear(c1); chk.inputs["Color2"].default_value = srgb_to_linear(c2)
    chk.inputs["Scale"].default_value = 0.5 / pv.get("turf_tile_m", 2.0)
    nt.links.new(geo.outputs["Position"], chk.inputs["Vector"]); nt.links.new(chk.outputs["Color"], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.9
    ob.data.materials.clear(); ob.data.materials.append(m)
    try: ob.is_shadow_catcher = False
    except AttributeError: pass
    return ob


def build_lights(helpers, style, monster_id, centre, radius):
    out = {}
    for key, L in style.get("lights", {}).items():
        kind = L.get("type", "AREA")
        name = f"CMG_Light_{monster_id}_{key}"
        old = bpy.data.objects.get(name)
        if old is not None and old.type == 'LIGHT' and old.data.type != kind:
            bpy.data.objects.remove(old, do_unlink=True)
        lt = _helper(name, "light", helpers, kind)
        lt.data.color = srgb_to_linear(L.get("color", "#FFFFFF"))[:3]
        dist = radius * 3.2
        if kind == 'SUN':
            lt.data.energy = L.get("energy", 3.5)
            lt.data.angle = math.radians(L.get("angle_deg", 3.0))
        else:
            # power is tuned for a ~2.5 m monster; scale with distance squared so bigger monsters stay lit the same
            lt.data.energy = L.get("power", 500) * (dist / 8.0) ** 2
            try: lt.data.shape = 'SQUARE'
            except TypeError: pass
            lt.data.size = L.get("size", 3.0) * max(1.0, radius / 2.5)
        lt.location = centre + direction(L.get("azimuth_deg", 0), L.get("elevation_deg", 30)) * dist
        _aim(lt, centre)
        out[key] = lt
    return out


def build_cameras(scene, root, helpers, style, monster_id):
    rc = style.get("render", {})
    scene.render.resolution_x = rc.get("resolution_x", 1024); scene.render.resolution_y = rc.get("resolution_y", 1024)
    scene.render.resolution_percentage = rc.get("resolution_percentage", 100)
    lo, hi, pts = monster_bounds(root)
    centre = (lo + hi) / 2
    diag = (hi - lo).length
    radius = diag / 2
    extent = max(hi.x - lo.x, hi.y - lo.y, hi.z - lo.z)
    ortho = max(extent, diag * 0.82) * rc.get("frame_margin", 1.12)
    cams = {}
    for view, d in rc.get("views", {}).items():
        cam = _helper(f"CMG_Cam_{monster_id}_{view}", "cam", helpers)
        cam.data.clip_end = diag * 60
        if isinstance(d, dict):
            cam.data.type = 'PERSP'; cam.data.lens = d.get("lens_mm", 50); cam.data.sensor_width = 36; cam.data.sensor_fit = 'AUTO'
            half_fov = math.atan(18.0 / cam.data.lens)
            dist = radius * d.get("margin", rc.get("frame_margin", 1.12)) / math.sin(half_fov)
            cam.location = centre + direction(d.get("azimuth_deg", 0), d.get("elevation_deg", 10)) * dist
            cam["cmg_backdrop"] = d.get("backdrop", "studio")
        else:
            cam.data.type = 'ORTHO'; cam.data.ortho_scale = ortho
            cam.location = centre + Vector(d).normalized() * diag * 4
            cam["cmg_backdrop"] = "studio"
        _aim(cam, centre)
        cams[view] = cam
    lights = build_lights(helpers, style, monster_id, centre, radius)
    grounds = {}
    if rc.get("ground_plane", True): grounds["studio"] = build_ground(helpers, style, monster_id, max(40.0, diag * 12))
    if any(isinstance(d, dict) and d.get("backdrop") == "turf" for d in rc.get("views", {}).values()):
        grounds["turf"] = build_turf(helpers, style, monster_id, max(80.0, diag * 30))
        grounds["turf"].hide_render = True
    bpy.context.view_layer.update()   # camera matrices current before the framing check
    return cams, {"ortho_scale": round(ortho, 3), "centre": [round(c, 3) for c in centre], "size": [round(v, 3) for v in (hi - lo)],
                  "lights": sorted(lights), "grounds": grounds}


def check_framing(scene, cams, root, margin=0.02):
    """Returns {view: {"ok": bool, "min": [x, y], "max": [x, y]}} in normalised frame coords (0..1)."""
    _, _, pts = monster_bounds(root)
    res = {}
    for view, cam in cams.items():
        cs = [world_to_camera_view(scene, cam, p) for p in pts]
        mn = [min(c.x for c in cs), min(c.y for c in cs)]; mx = [max(c.x for c in cs), max(c.y for c in cs)]
        ok = mn[0] >= margin and mn[1] >= margin and mx[0] <= 1 - margin and mx[1] <= 1 - margin and all(c.z > 0 for c in cs)
        res[view] = {"ok": ok, "min": [round(v, 3) for v in mn], "max": [round(v, 3) for v in mx]}
    return res


def _ortho_cam(name, helpers, cam_def):
    """Blender ORTHO camera matching a projection.camera() definition exactly (same centre / axes / scale)."""
    from mathutils import Matrix
    cam = _helper(name, "cam", helpers)
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = cam_def["ortho_scale"]; cam.data.sensor_fit = 'AUTO'
    r, u, f, c = (Vector(cam_def[k]) for k in ("right", "up", "forward", "centre"))
    dist = cam_def["ortho_scale"] * 4
    loc = c - f * dist
    cam.matrix_world = Matrix(((r.x, u.x, -f.x, loc.x), (r.y, u.y, -f.y, loc.y), (r.z, u.z, -f.z, loc.z), (0, 0, 0, 1)))
    cam.data.clip_start = 0.01; cam.data.clip_end = dist * 3
    cam["cmg_backdrop"] = "studio"
    return cam


def build_v6_cameras(scene, root, helpers, style, monster_id, ortho_defs, head_pos, H):
    """Spec 6.0 section 13: orthographic front / side / back / top (shared definitions with the QA raster),
    hero 3/4 (35 deg az, 18 deg el, 50 mm) and gameplay (30 / 42 / 45 mm, turf) kept from V5, plus a face
    close-up (70 mm aimed at the head). Returns (cams, frame) like build_cameras."""
    rc = dict(style.get("render", {}))
    persp = {k: rc["views"][k] for k in ("three_quarter", "gameplay_view") if k in rc.get("views", {})}
    st = dict(style); st["render"] = dict(rc, views=persp)
    cams, frame = build_cameras(scene, root, helpers, st, monster_id)
    for v, d in ortho_defs.items():
        cams[v] = _ortho_cam(f"CMG_Cam_{monster_id}_{v}", helpers, d)
    fc = _helper(f"CMG_Cam_{monster_id}_face", "cam", helpers)
    fc.data.type = 'PERSP'; fc.data.lens = 70; fc.data.sensor_width = 36
    target = Vector(head_pos) + Vector((0, 0, 0.15 * H))
    half = math.atan(18.0 / 70)
    fc.location = target + direction(20, 8) * (1.9 * H / math.tan(half))
    _aim(fc, target); fc["cmg_backdrop"] = "studio"; fc.data.clip_end = 500
    cams["face"] = fc
    bpy.context.view_layer.update()
    frame["ortho"] = ortho_defs
    return cams, frame
