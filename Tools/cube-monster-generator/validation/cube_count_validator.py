"""Cube count in the built scene: meshes under the root must be within [min, max]; above target = warning."""


def check(root, cube_min, cube_target, cube_max):
    errors, warnings = [], []
    members = [root] + list(root.children_recursive)
    n = sum(1 for o in members if o.type == 'MESH')
    if n < cube_min: errors.append(f"Cube count {n} is below the minimum {cube_min}.")
    if n > cube_max: errors.append(f"Cube count {n} exceeds the maximum {cube_max}.")
    if cube_target < n <= cube_max: warnings.append(f"Cube count {n} is above the target {cube_target}.")
    unexpected = [o.name for o in members if o.type not in ('MESH', 'EMPTY')]
    if unexpected: errors.append(f"Unexpected object types under the root: {unexpected}")
    return errors, warnings, {"cubes": n, "objects": len(members), "min": cube_min, "target": cube_target, "max": cube_max}
