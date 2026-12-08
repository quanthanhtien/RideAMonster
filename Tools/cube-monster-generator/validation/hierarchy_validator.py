"""Hierarchy checks: root exists at the origin, required pivots are PLAIN_AXES empties under the root,
no orphans in the monster collection, every mesh is a descendant of a pivot or the root, unique names."""
import re


def check(root, collection, required_pivots, name_of=lambda n: n):
    errors, warnings = [], []
    if root is None:
        return ["Root object missing."], [], {}
    if root.location.length > 1e-6: errors.append(f"Root '{root.name}' is not at the origin ({tuple(round(v, 3) for v in root.location)}).")
    if root.parent is not None: errors.append(f"Root '{root.name}' has a parent.")
    members = set([root] + list(root.children_recursive))
    for pv in required_pivots:
        nm = name_of(pv)
        ob = next((o for o in members if o.name == nm), None)
        if ob is None: errors.append(f"Required pivot '{nm}' is missing under the root.")
        elif ob.type != 'EMPTY': errors.append(f"Pivot '{nm}' must be an EMPTY (is {ob.type}).")
        elif ob.empty_display_type != 'PLAIN_AXES': warnings.append(f"Pivot '{nm}' display type is {ob.empty_display_type} (spec: PLAIN_AXES).")
    orphans = [o.name for o in collection.objects if o not in members]
    if orphans: errors.append(f"Orphan objects in the monster collection (not under the root): {orphans}")
    dup = [o.name for o in members if re.search(r"\.\d{3}$", o.name)]
    if dup: errors.append(f"Auto-renamed duplicates (name clash): {dup}")
    meshes_with_mesh_parent = [o.name for o in members if o.type == 'MESH' and o.parent is not None and o.parent.type == 'MESH']
    if meshes_with_mesh_parent:
        warnings.append(f"{len(meshes_with_mesh_parent)} cubes are parented to other cubes (allowed): {meshes_with_mesh_parent[:5]}")
    pivots = sorted(o.name for o in members if o.type == 'EMPTY' and o is not root)
    return errors, warnings, {"root": root.name, "pivots": pivots, "objects": len(members)}
