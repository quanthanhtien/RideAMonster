"""The ONLY way monster code may create geometry.

create_cube() builds an axis-aligned box mesh (8 verts, 6 quad faces) with the full dimensions baked
into the mesh (object scale stays (1, 1, 1), the same result as applying scale), then places it:
- space="world": position = world-space cube centre (v1 blueprints), parent keeps the world placement;
- space="local": position/rotation are relative to the parent (v2 blueprints);
- create_cube_matrix(): full pivot-local 4x4 matrix (spec 6.0 resolved blueprints; root -> pivot-local
  conversion is done once by the caller).
Rotation is Euler XYZ in degrees. Every cube is tagged ("cmg_cube" = True, "cmg_role") and registered
so validators can prove that all meshes came from here. No bevel, no subdivision, flat shading.
"""
import math

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

_registry = []


def reset_registry():
    _registry.clear()


def registry():
    return list(_registry)


def create_cube(name, position, rotation_deg, dimensions, material, parent, role, collection, space="world"):
    if any(d <= 0 for d in dimensions):
        raise ValueError(f"{name}: dimensions must be > 0, got {dimensions}")
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co = Vector((v.co.x * dimensions[0], v.co.y * dimensions[1], v.co.z * dimensions[2]))
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for poly in me.polygons:
        poly.use_smooth = False
    ob = bpy.data.objects.new(name, me)
    if ob.name != name:
        raise RuntimeError(f"Object name clash: '{name}' already exists in this .blend (got '{ob.name}').")
    collection.objects.link(ob)
    if material is not None:
        me.materials.append(material)
    rot = Euler([math.radians(a) for a in rotation_deg], 'XYZ')
    if space == "local" and parent is not None:
        ob.parent = parent
        ob.matrix_parent_inverse = Matrix.Identity(4)
        ob.location = Vector(position)
        ob.rotation_euler = rot
    else:
        ob.location = Vector(position)
        ob.rotation_euler = rot
        if parent is not None:
            bpy.context.view_layer.update()
            ob.parent = parent
            ob.matrix_parent_inverse = parent.matrix_world.inverted()
    ob["cmg_cube"] = True
    ob["cmg_role"] = role
    ob["cmg_dimensions"] = list(dimensions)
    _registry.append(ob.name)
    return ob


def create_cube_matrix(name, local_matrix, dimensions, material, parent, role, collection):
    """Spec 6.0: box with baked dimensions placed by a pivot-local 4x4 matrix (rotation + translation only)."""
    ob = create_cube(name, (0, 0, 0), (0, 0, 0), dimensions, material, None, role, collection)
    ob.parent = parent
    ob.matrix_parent_inverse = Matrix.Identity(4)
    ob.matrix_basis = Matrix(local_matrix)
    return ob
