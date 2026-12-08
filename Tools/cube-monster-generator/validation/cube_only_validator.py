"""Scene-side geometry checks (run inside Blender after building).

check(root, registry) -> (errors, warnings, stats)
- every mesh under the root came from cube_builder (tag + registry), is an axis-aligned box in local space
  (8 verts, 12 edges, 6 quad faces, exactly 2 distinct x / y / z values), has no modifiers, flat shading;
- no other object types besides empties and meshes; no orphans outside the root in the monster scene;
- no Blender auto-renamed duplicates (".001").
"""
import re


def _distinct(vals, eps=1e-5):
    out = []
    for v in sorted(vals):
        if not out or abs(v - out[-1]) > eps: out.append(v)
    return out


def check(scene, root, registry, cube_count_max):
    errors, warnings = [], []
    members = [root] + list(root.children_recursive)
    meshes = [o for o in members if o.type == 'MESH']
    for o in members:
        if o.type not in ('MESH', 'EMPTY'): errors.append(f"{o.name}: object type {o.type} is not allowed under the root.")
        if re.search(r"\.\d{3}$", o.name): errors.append(f"{o.name}: auto-renamed duplicate (name clash).")
    for o in meshes:
        me = o.data
        if not o.get("cmg_cube") or o.name not in registry:
            errors.append(f"{o.name}: mesh was not created by cube_builder.create_cube.")
        if o.modifiers: errors.append(f"{o.name}: has modifiers {[m.type for m in o.modifiers]} (bevel/subdivision/etc. forbidden).")
        if len(me.vertices) != 8 or len(me.edges) != 12 or len(me.polygons) != 6 or any(len(p.vertices) != 4 for p in me.polygons):
            errors.append(f"{o.name}: not a cube ({len(me.vertices)} verts, {len(me.edges)} edges, {len(me.polygons)} faces).")
        else:
            for axis in range(3):
                if len(_distinct([v.co[axis] for v in me.vertices])) != 2:
                    errors.append(f"{o.name}: vertices do not form a box on axis {'XYZ'[axis]}."); break
        if any(p.use_smooth for p in me.polygons): warnings.append(f"{o.name}: smooth shading (style asks for flat).")
    outside = [o.name for o in scene.objects if o not in members and not o.get("cmg_helper")]
    if outside: errors.append(f"Objects in the monster scene outside the root: {outside}")
    if len(meshes) > cube_count_max: errors.append(f"Cube count {len(meshes)} exceeds max {cube_count_max}.")
    if len(meshes) != len(registry): errors.append(f"Registry has {len(registry)} cubes but the scene has {len(meshes)} meshes.")
    stats = {"cubes": len(meshes), "empties": len(members) - len(meshes), "objects": len(members)}
    return errors, warnings, stats
