"""Solid-colour, flat, matte materials from the blueprint palette (one per colour key, reused by parts).
Principled BSDF (spec 4.0): roughness 0.75, Specular IOR Level 0.25 (crisp toy plastic); keys listed in
style material.emission (default eye + accent_1 at 0.2) glow slightly so accents stay vivid in sunlight. No textures, no noise nodes."""
import bpy


def srgb_to_linear(hexcode):
    h = hexcode.lstrip("#")
    c = [int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]
    return [(x / 12.92) if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c] + [1.0]


def _set(bsdf, names, value):
    for n in names:
        if n in bsdf.inputs:
            bsdf.inputs[n].default_value = value
            return True
    return False


def build_materials(prefix, colors, style):
    """Returns {colour key: material}. Existing materials with the same name are updated (deterministic)."""
    mats = {}
    ms = style.get("material", {})
    for key, hexcode in colors.items():
        name = f"{prefix}_{key}"
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")   # by type, never by (localised) name
        col = srgb_to_linear(hexcode)
        bsdf.inputs["Base Color"].default_value = col
        bsdf.inputs["Roughness"].default_value = ms.get("roughness", 0.75)
        bsdf.inputs["Metallic"].default_value = ms.get("metallic", 0.0)
        _set(bsdf, ("Specular IOR Level", "Specular"), ms.get("specular_ior_level", 0.25))
        glow = ms.get("emission", {}).get(key, ms.get("eye_emission_strength", 0) if key == "eye" else 0)
        if glow:
            _set(bsdf, ("Emission Color", "Emission"), col)
            _set(bsdf, ("Emission Strength",), glow)
        else:
            _set(bsdf, ("Emission Strength",), 0.0)
        m.diffuse_color = col
        m["cmg_color"] = hexcode
        mats[key] = m
    return mats
