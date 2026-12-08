"""Root and animation pivots as PLAIN_AXES empties. Geometry is parented to pivots, so rotating a pivot
moves its part. Pivot positions come from the blueprint (no assumed human joints).
space="local": position relative to the parent (v2); "world": world position (v1)."""
import bpy
from mathutils import Matrix, Vector


def create_empty(name, position, parent, collection, category, space="world"):
    e = bpy.data.objects.new(name, None)
    if e.name != name:
        raise RuntimeError(f"Object name clash: '{name}' already exists in this .blend (got '{e.name}').")
    e.empty_display_type = 'PLAIN_AXES'
    e.empty_display_size = 0.25
    collection.objects.link(e)
    if space == "local" and parent is not None:
        e.parent = parent
        e.matrix_parent_inverse = Matrix.Identity(4)
        e.location = Vector(position)
    else:
        e.location = Vector(position)
        if parent is not None:
            bpy.context.view_layer.update()
            e.parent = parent
            e.matrix_parent_inverse = parent.matrix_world.inverted()
    e["cmg_pivot"] = category
    return e
