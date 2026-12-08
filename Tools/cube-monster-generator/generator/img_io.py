"""PNG read / write as numpy arrays (row 0 = image top). Uses PIL when available (system Python), otherwise
Blender's image API (Blender's Python ships numpy but not PIL)."""
import numpy as np


def read(path):
    """-> float32 HxWx4 in 0..1."""
    try:
        from PIL import Image
        im = Image.open(path).convert("RGBA")
        return np.asarray(im, dtype=np.float32) / 255.0
    except ImportError:
        import bpy
        im = bpy.data.images.load(path, check_existing=False)
        w, h = im.size
        px = np.empty(w * h * 4, dtype=np.float32); im.pixels.foreach_get(px)
        bpy.data.images.remove(im)
        return np.flipud(px.reshape(h, w, 4)).copy()


def write(path, arr):
    """arr: HxW (bool / gray), HxWx3 or HxWx4, uint8 or float 0..1."""
    a = np.asarray(arr)
    if a.dtype == bool: a = a.astype(np.float32)
    if a.dtype != np.uint8: a = (np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)
    if a.ndim == 2: a = np.repeat(a[..., None], 3, -1)
    if a.shape[2] == 3: a = np.concatenate([a, np.full(a.shape[:2] + (1,), 255, np.uint8)], -1)
    try:
        from PIL import Image
        Image.fromarray(a, "RGBA").save(path)
    except ImportError:
        import bpy
        h, w = a.shape[:2]
        im = bpy.data.images.new("CMG_tmp_io", w, h, alpha=True)
        im.pixels.foreach_set((np.flipud(a).astype(np.float32) / 255.0).ravel())
        im.filepath_raw = path; im.file_format = 'PNG'; im.save()
        bpy.data.images.remove(im)
    return path
