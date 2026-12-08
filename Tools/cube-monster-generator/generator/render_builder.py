"""Phase 4 rendering: every configured view through its camera, plus a labelled contact sheet.

Output: output/previews/<id>/<version>/{three_quarter,gameplay_view,front,side}.png + contact_sheet.png (2x2).
Per view the backdrop is switched: "studio" = shadow-catcher floor + light sky colour, "turf" = green
checkerboard game floor + cyan sky. The world lights the scene with the sky-fill colour but shows the
backdrop colour to the camera (Light Path "Is Camera Ray" mix), so fill and background are independent.
The contact sheet is assembled with numpy inside Blender (Blender's Python has no PIL); labels use a
tiny built-in 5x7 pixel font, so no extra packages are needed.
"""
import os

import bpy
import numpy as np

from material_builder import srgb_to_linear

# 5x7 glyphs (rows top->bottom, '#' = on) for the characters used in labels / ids
_GLYPHS = {
    "A": [" ### ", "#   #", "#   #", "#####", "#   #", "#   #", "#   #"], "B": ["#### ", "#   #", "#   #", "#### ", "#   #", "#   #", "#### "],
    "C": [" ####", "#    ", "#    ", "#    ", "#    ", "#    ", " ####"], "D": ["#### ", "#   #", "#   #", "#   #", "#   #", "#   #", "#### "],
    "E": ["#####", "#    ", "#    ", "#### ", "#    ", "#    ", "#####"], "F": ["#####", "#    ", "#    ", "#### ", "#    ", "#    ", "#    "],
    "G": [" ####", "#    ", "#    ", "#  ##", "#   #", "#   #", " ### "], "H": ["#   #", "#   #", "#   #", "#####", "#   #", "#   #", "#   #"],
    "I": ["#####", "  #  ", "  #  ", "  #  ", "  #  ", "  #  ", "#####"], "J": ["  ###", "   # ", "   # ", "   # ", "#  # ", "#  # ", " ##  "],
    "K": ["#   #", "#  # ", "# #  ", "##   ", "# #  ", "#  # ", "#   #"], "L": ["#    ", "#    ", "#    ", "#    ", "#    ", "#    ", "#####"],
    "M": ["#   #", "## ##", "# # #", "#   #", "#   #", "#   #", "#   #"], "N": ["#   #", "##  #", "# # #", "#  ##", "#   #", "#   #", "#   #"],
    "O": [" ### ", "#   #", "#   #", "#   #", "#   #", "#   #", " ### "], "P": ["#### ", "#   #", "#   #", "#### ", "#    ", "#    ", "#    "],
    "Q": [" ### ", "#   #", "#   #", "#   #", "# # #", "#  # ", " ## #"], "R": ["#### ", "#   #", "#   #", "#### ", "# #  ", "#  # ", "#   #"],
    "S": [" ####", "#    ", "#    ", " ### ", "    #", "    #", "#### "], "T": ["#####", "  #  ", "  #  ", "  #  ", "  #  ", "  #  ", "  #  "],
    "U": ["#   #", "#   #", "#   #", "#   #", "#   #", "#   #", " ### "], "V": ["#   #", "#   #", "#   #", "#   #", "#   #", " # # ", "  #  "],
    "W": ["#   #", "#   #", "#   #", "# # #", "# # #", "## ##", "#   #"], "X": ["#   #", "#   #", " # # ", "  #  ", " # # ", "#   #", "#   #"],
    "Y": ["#   #", "#   #", " # # ", "  #  ", "  #  ", "  #  ", "  #  "], "Z": ["#####", "    #", "   # ", "  #  ", " #   ", "#    ", "#####"],
    "0": [" ### ", "#   #", "#  ##", "# # #", "##  #", "#   #", " ### "], "1": ["  #  ", " ##  ", "  #  ", "  #  ", "  #  ", "  #  ", " ### "],
    "2": [" ### ", "#   #", "    #", "   # ", "  #  ", " #   ", "#####"], "3": ["#### ", "    #", "    #", " ### ", "    #", "    #", "#### "],
    "4": ["#   #", "#   #", "#   #", "#####", "    #", "    #", "    #"], "5": ["#####", "#    ", "#    ", "#### ", "    #", "    #", "#### "],
    "6": [" ### ", "#    ", "#    ", "#### ", "#   #", "#   #", " ### "], "7": ["#####", "    #", "   # ", "  #  ", "  #  ", "  #  ", "  #  "],
    "8": [" ### ", "#   #", "#   #", " ### ", "#   #", "#   #", " ### "], "9": [" ### ", "#   #", "#   #", " ####", "    #", "    #", " ### "],
    " ": ["     "] * 7, "-": ["     ", "     ", "     ", "#####", "     ", "     ", "     "], "/": ["    #", "    #", "   # ", "  #  ", " #   ", "#    ", "#    "],
}
LABELS = {"gameplay_view": "GAMEPLAY VIEW", "front": "FRONT", "side": "SIDE", "back": "BACK", "three_quarter": "THREE QUARTER", "top": "TOP", "face": "FACE"}


def _draw_text(img, text, x, y, scale, color):
    """img: HxWx4 float array with row 0 = TOP. Draws text with its top-left at (x, y)."""
    cx = x
    for ch in text.upper():
        g = _GLYPHS.get(ch, _GLYPHS[" "])
        for r, row in enumerate(g):
            for c, on in enumerate(row):
                if on == "#":
                    y0, x0 = y + r * scale, cx + c * scale
                    img[y0:y0 + scale, x0:x0 + scale, :3] = color
                    img[y0:y0 + scale, x0:x0 + scale, 3] = 1.0
        cx += 6 * scale
    return cx


def _text_width(text, scale):
    return len(text) * 6 * scale - scale


def _load_rgba(path):
    im = bpy.data.images.load(path, check_existing=False)
    w, h = im.size
    px = np.empty(w * h * 4, dtype=np.float32); im.pixels.foreach_get(px)
    bpy.data.images.remove(im)
    return np.flipud(px.reshape(h, w, 4))   # Blender pixels start bottom-left; make row 0 = top


def contact_sheet(paths, out_path, title, columns=2, bg_hex="#B2D6F5"):
    order = [v for v in ("three_quarter", "gameplay_view", "front", "side", "back", "top", "face") if v in paths]
    tiles = [(_load_rgba(paths[v]), v) for v in order]
    th, tw = tiles[0][0].shape[:2]
    pad, head = 16, 70
    rows = (len(tiles) + columns - 1) // columns
    H, W = head + rows * (th + pad) + pad, columns * (tw + pad) + pad
    bg = np.array(srgb_to_linear(bg_hex)[:3], dtype=np.float32) * 0.85
    sheet = np.ones((H, W, 4), dtype=np.float32); sheet[..., :3] = bg
    dark, white = np.array([0.02, 0.02, 0.06], np.float32), np.array([1, 1, 1], np.float32)
    t = title.upper()[:40]
    _draw_text(sheet, t, (W - _text_width(t, 6)) // 2, 16, 6, dark)
    for i, (img, view) in enumerate(tiles):
        r, c = divmod(i, columns)
        y, x = head + pad + r * (th + pad), pad + c * (tw + pad)
        sheet[y:y + th, x:x + tw] = img
        lab = LABELS.get(view, view.upper()); s = 4
        lw = _text_width(lab, s)
        lx, ly = x + (tw - lw) // 2, y + 18
        sheet[ly - 10:ly + 7 * s + 10, lx - 18:lx + lw + 18, :3] = dark   # label plate
        _draw_text(sheet, lab, lx, ly, s, white)
    out = bpy.data.images.new("CMG_ContactSheet", W, H, alpha=True)
    out.pixels.foreach_set(np.flipud(sheet).ravel())
    out.filepath_raw = out_path; out.file_format = 'PNG'; out.save()
    bpy.data.images.remove(out)
    return out_path


def configure_engine(scene, rc):
    """Cycles (denoised, rc samples) when available, else EEVEE with raytracing (AO + soft raytraced shadows).
    Returns the engine actually used."""
    wanted = [rc.get("render_engine", "CYCLES"), rc.get("fallback_engine", "BLENDER_EEVEE"), "BLENDER_EEVEE_NEXT", "BLENDER_EEVEE"]
    used = None
    for eng in wanted:
        try:
            scene.render.engine = eng; used = eng; break
        except TypeError:
            continue
    if used == "CYCLES":
        scene.cycles.samples = rc.get("samples", 48)
        scene.cycles.use_denoising = rc.get("use_denoising", True)
        try: scene.cycles.denoiser = 'OPENIMAGEDENOISE'
        except TypeError: pass
        try: scene.cycles.device = 'GPU'
        except TypeError: pass
    else:
        ao = rc.get("ambient_occlusion", {})
        ee = scene.eevee
        for attr, val in (("taa_render_samples", rc.get("eevee_samples", 64)), ("use_raytracing", True), ("use_shadows", True),
                          ("shadow_ray_count", 2), ("shadow_step_count", 8), ("use_gtao", True), ("fast_gi_distance", ao.get("distance", 0.4)),
                          ("gtao_distance", ao.get("distance", 0.4)), ("gtao_factor", ao.get("factor", 1.0)),
                          ("use_soft_shadows", True)):
            if hasattr(ee, attr):
                try: setattr(ee, attr, val)
                except (TypeError, AttributeError): pass
        try: ee.ray_tracing_method = 'SCREEN'
        except (TypeError, AttributeError): pass
    return used


def _world(style):
    pv = style.get("preview", {})
    world = bpy.data.worlds.get("CMG_World") or bpy.data.worlds.new("CMG_World")
    world.use_nodes = True
    nt = world.node_tree
    for n in list(nt.nodes): nt.nodes.remove(n)
    out = nt.nodes.new("ShaderNodeOutputWorld")
    fill = nt.nodes.new("ShaderNodeBackground"); fill.name = "CMG_Fill"
    show = nt.nodes.new("ShaderNodeBackground"); show.name = "CMG_Backdrop"
    path = nt.nodes.new("ShaderNodeLightPath"); mix = nt.nodes.new("ShaderNodeMixShader")
    fill.inputs[0].default_value = srgb_to_linear(pv.get("sky_fill", "#9EE8FF")); fill.inputs[1].default_value = pv.get("sky_fill_strength", 0.85)
    show.inputs[1].default_value = 1.0
    nt.links.new(path.outputs["Is Camera Ray"], mix.inputs[0])
    nt.links.new(fill.outputs[0], mix.inputs[1]); nt.links.new(show.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], out.inputs[0])
    return world, show


def _find_or_build_turf(scene, style):
    """gameplay_view must ALWAYS show the checkerboard turf: reuse the scene's turf or build one."""
    turf = next((o for o in scene.objects if o.name.startswith("CMG_Turf_")), None)
    if turf is not None: return turf
    import camera_builder
    mid = scene.get("cmg_monster", scene.name)
    helpers = bpy.data.collections.get(f"CMG_Helpers_{mid}") or scene.collection
    return camera_builder.build_turf(helpers, style, mid, 120.0)


def _set_backdrop(kind, show, grounds, pv):
    show.inputs[0].default_value = srgb_to_linear(pv.get("sky_backdrop", "#4DD8FF") if kind == "turf" else pv.get("background", "#9ED9F5"))
    for k, g in grounds.items():
        g.hide_render = (k != kind)


def render_views(scene, cams, out_dir, style, views=None, grounds=None):
    rc, pv = style.get("render", {}), style.get("preview", {})
    views = views or rc.get("render_views", ["three_quarter", "gameplay_view", "front", "side"])
    grounds = dict(grounds or {})
    if any(cams[v].get("cmg_backdrop") == "turf" for v in views) and "turf" not in grounds:
        grounds["turf"] = _find_or_build_turf(scene, style)
    os.makedirs(out_dir, exist_ok=True)
    world, show = _world(style)
    scene.world = world
    try: scene.view_settings.view_transform = pv.get("view_transform", "Standard")
    except TypeError: pass
    scene.render.resolution_x = rc.get("resolution_x", 1024); scene.render.resolution_y = rc.get("resolution_y", 1024)
    scene.render.resolution_percentage = rc.get("resolution_percentage", 100)
    scene.render.image_settings.file_format = 'PNG'
    scene.render.film_transparent = False
    engine = configure_engine(scene, rc)
    paths = {}
    turf_ok = {}
    for v in views:
        kind = cams[v].get("cmg_backdrop", "studio")
        _set_backdrop(kind, show, grounds, pv)
        if kind == "turf": turf_ok[v] = bool(grounds.get("turf")) and not grounds["turf"].hide_render
        scene.camera = cams[v]
        scene.render.filepath = os.path.join(out_dir, f"{v}.png")
        bpy.ops.render.render(write_still=True, scene=scene.name)
        paths[v] = scene.render.filepath
    for k, g in grounds.items(): g.hide_render = (k != "studio")
    paths["_engine"] = engine
    paths["_turf"] = turf_ok
    return paths


def tile_sheet(items, out_path, title, columns=4, bg_hex="#B2D6F5"):
    """items: [(png path, label)] -> labelled grid (all tiles resized by nearest to the first tile's size)."""
    tiles = []
    for path, label in items:
        img = _load_rgba(path)
        tiles.append((img, label))
    th, tw = tiles[0][0].shape[:2]
    pad, head = 16, 70
    rows = (len(tiles) + columns - 1) // columns
    H, W = head + rows * (th + pad) + pad, columns * (tw + pad) + pad
    sheet = np.ones((H, W, 4), dtype=np.float32); sheet[..., :3] = np.array(srgb_to_linear(bg_hex)[:3], np.float32) * 0.85
    dark, white = np.array([0.02, 0.02, 0.06], np.float32), np.array([1, 1, 1], np.float32)
    t = title.upper()[:48]
    _draw_text(sheet, t, max(4, (W - _text_width(t, 6)) // 2), 16, 6, dark)
    for i, (img, label) in enumerate(tiles):
        if img.shape[:2] != (th, tw):
            yy = (np.arange(th) * img.shape[0] / th).astype(int); xx = (np.arange(tw) * img.shape[1] / tw).astype(int)
            img = img[yy][:, xx]
        if img.shape[2] == 4:      # composite transparent tiles over the sheet colour
            a = img[..., 3:4]; img = np.concatenate([img[..., :3] * a + sheet[0, 0, :3] * (1 - a), np.ones_like(a)], -1)
        r, c = divmod(i, columns)
        y, x = head + pad + r * (th + pad), pad + c * (tw + pad)
        sheet[y:y + th, x:x + tw] = img
        lab = label.upper(); s = 3 if tw < 700 else 4
        lw = _text_width(lab, s); lx, ly = x + (tw - lw) // 2, y + 14
        sheet[ly - 8:ly + 7 * s + 8, lx - 14:lx + lw + 14, :3] = dark
        _draw_text(sheet, lab, lx, ly, s, white)
    out = bpy.data.images.new("CMG_TileSheet", W, H, alpha=True)
    out.pixels.foreach_set(np.flipud(sheet).ravel())
    out.filepath_raw = out_path; out.file_format = 'PNG'; out.save()
    bpy.data.images.remove(out)
    return out_path


def render_passes(scene, cams, views, out_dir, role_rgb, res_px=512):
    """Spec 6.0 section 13: mask + role-ID pass with the SAME cameras (Workbench, flat object colours, no AA,
    transparent film, helpers hidden). role_rgb: {object name: (r, g, b) 0..1}. Returns {view: png path};
    alpha > 0.5 is the silhouette mask. Engine / colours / visibility are restored afterwards."""
    r = scene.render
    keep = (r.engine, r.film_transparent, r.resolution_x, r.resolution_y, r.resolution_percentage, scene.camera)
    hidden = [o for o in scene.objects if o.get("cmg_helper") and o.type == 'MESH' and not o.hide_render]
    for o in hidden: o.hide_render = True
    colors = {}
    for name, rgb in role_rgb.items():
        ob = bpy.data.objects.get(name)
        if ob is not None: colors[name] = tuple(ob.color); ob.color = (rgb[0], rgb[1], rgb[2], 1.0)
    out = {}
    try:
        r.engine = 'BLENDER_WORKBENCH'
        sh = scene.display.shading
        for attr, val in (("light", 'FLAT'), ("color_type", 'OBJECT'), ("show_shadows", False), ("show_cavity", False),
                          ("show_object_outline", False), ("show_specular_highlight", False)):
            try: setattr(sh, attr, val)
            except (TypeError, AttributeError): pass
        try: scene.display.render_aa = 'OFF'
        except TypeError: pass
        try: scene.view_settings.view_transform = 'Standard'
        except TypeError: pass
        r.film_transparent = True; r.resolution_x = r.resolution_y = res_px; r.resolution_percentage = 100
        r.image_settings.file_format = 'PNG'; r.image_settings.color_mode = 'RGBA'
        for v in views:
            scene.camera = cams[v]
            r.filepath = os.path.join(out_dir, f"pass_{v}.png")
            bpy.ops.render.render(write_still=True, scene=scene.name)
            out[v] = r.filepath
    finally:
        r.engine, r.film_transparent, r.resolution_x, r.resolution_y, r.resolution_percentage, scene.camera = keep
        for o in hidden: o.hide_render = False
        for name, c in colors.items(): bpy.data.objects[name].color = c
    return out
