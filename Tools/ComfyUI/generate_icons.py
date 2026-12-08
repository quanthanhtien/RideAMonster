"""
Icons for Ride a Monster made with the local ComfyUI (DreamShaperXL Turbo + BiRefNet_toonout background removal).

Run (ComfyUI must be running at 127.0.0.1:8188):
    <ComfyUI>/python_embeded/python.exe Tools/ComfyUI/generate_icons.py [key ...] [--force] [--variants N]
Output: Assets/_Game/Resources/UI/Generated/<key>.png  (with --variants: <key>_v<i>.png to pick from)
"""
import io, json, os, random, sys, time, urllib.parse, urllib.request
from PIL import Image

SERVER = "http://127.0.0.1:8188"
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT_DIR = os.path.join(ROOT, "Assets", "_Game", "Resources", "UI", "Generated")
CHECKPOINT = "DreamShaperXL_Turbo_v2_1.safetensors"

# matches the Steal-an-Egg UI set: glossy, bold dark outline, bright cartoon colours
ICON = ("mobile game icon, glossy cartoon style, bold thick dark outline, bright saturated colors, soft 3d shading, "
        "shiny highlights, single object centered, full object visible, isolated on plain white background")
NEGATIVE = ("text, letters, numbers, watermark, signature, logo, people, character, multiple objects, cropped, cut off, "
            "frame, border, blurry, photo, realistic, dark background, scenery")

ASSETS = {
    "ic_revive": ("red heart with two white angel wings on the sides, golden crown ornament on top, "
                  "green circular arrow wrapping around the bottom of the heart, revive extra life symbol", 512),
}


def api(path, data=None):
    req = urllib.request.Request(SERVER + path, data=json.dumps(data).encode() if data is not None else None,
                                 headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=60) as r:
        return json.loads(r.read())


def workflow(prompt, seed):
    return {
        "1": {"class_type": "CheckpointLoaderSimple", "inputs": {"ckpt_name": CHECKPOINT}},
        "2": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["1", 1], "text": prompt + ", " + ICON}},
        "3": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["1", 1], "text": NEGATIVE}},
        "4": {"class_type": "EmptyLatentImage", "inputs": {"width": 1024, "height": 1024, "batch_size": 1}},
        "5": {"class_type": "KSampler", "inputs": {"model": ["1", 0], "positive": ["2", 0], "negative": ["3", 0],
                                                   "latent_image": ["4", 0], "seed": seed, "steps": 8, "cfg": 2.0,
                                                   "sampler_name": "dpmpp_sde", "scheduler": "karras", "denoise": 1.0}},
        "6": {"class_type": "VAEDecode", "inputs": {"samples": ["5", 0], "vae": ["1", 2]}},
        "7": {"class_type": "SaveImage", "inputs": {"images": ["6", 0], "filename_prefix": "rideamonster/rgb"}},
        "8": {"class_type": "BiRefNetRMBG", "inputs": {"image": ["6", 0], "model": "BiRefNet_toonout", "sensitivity": 1.0,
                                                       "mask_blur": 0, "mask_offset": 0, "invert_output": False,
                                                       "refine_foreground": False, "background": "Alpha"}},
        "10": {"class_type": "MaskToImage", "inputs": {"mask": ["8", 1]}},
        "11": {"class_type": "SaveImage", "inputs": {"images": ["10", 0], "filename_prefix": "rideamonster/mask"}},
    }


def run(wf):
    pid = api("/prompt", {"prompt": wf})["prompt_id"]
    while True:
        time.sleep(1.0)
        hist = api("/history/" + pid)
        if pid in hist:
            e = hist[pid]
            if e.get("status", {}).get("status_str") == "error":
                raise RuntimeError(json.dumps(e["status"].get("messages", []))[:2000])
            return e["outputs"]


def fetch(img):
    q = urllib.parse.urlencode({"filename": img["filename"], "subfolder": img["subfolder"], "type": img["type"]})
    with urllib.request.urlopen(SERVER + "/view?" + q, timeout=60) as r:
        return Image.open(io.BytesIO(r.read())).copy()


def generate(name, prompt, size, seed):
    out = run(workflow(prompt, seed))
    rgb = fetch(out["7"]["images"][0]).convert("RGB")
    mask = fetch(out["11"]["images"][0]).convert("L")
    img = rgb.convert("RGBA"); img.putalpha(mask)
    bbox = mask.point(lambda v: 255 if v > 24 else 0).getbbox()
    if bbox:
        pad = int(max(bbox[2] - bbox[0], bbox[3] - bbox[1]) * 0.03)
        img = img.crop((max(0, bbox[0] - pad), max(0, bbox[1] - pad), min(img.width, bbox[2] + pad), min(img.height, bbox[3] + pad)))
    img.thumbnail((size, size), Image.LANCZOS)
    os.makedirs(OUT_DIR, exist_ok=True)
    path = os.path.join(OUT_DIR, name + ".png")
    img.save(path)
    print("  saved", path, img.size)


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    force = "--force" in sys.argv
    variants = 0
    if "--variants" in sys.argv:
        variants = int(sys.argv[sys.argv.index("--variants") + 1]); args = [a for a in args if not a.isdigit()]
    for key in args or list(ASSETS):
        prompt, size = ASSETS[key]
        if variants:
            for i in range(variants):
                generate(f"{key}_v{i}", prompt, size, random.Random(key + str(i)).randint(1, 2 ** 31))
        else:
            if os.path.exists(os.path.join(OUT_DIR, key + ".png")) and not force:
                print("skip", key); continue
            generate(key, prompt, size, random.Random(key).randint(1, 2 ** 31))


if __name__ == "__main__":
    main()
