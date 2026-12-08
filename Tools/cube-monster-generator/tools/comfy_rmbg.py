"""Background removal for reference panels with the LOCAL ComfyUI (BiRefNet_toonout, node BiRefNetRMBG).

    python -I -X utf8 tools/comfy_rmbg.py <in.png> <out_mask.png> [--server http://127.0.0.1:8188]

Uploads the image to the local server, runs LoadImage -> BiRefNetRMBG -> SaveImage(MASK_IMAGE) and downloads the
mask (white = foreground). Start the server first (see the global CLAUDE.md):
    python_embeded\\python.exe -s ComfyUI\\main.py --windows-standalone-build --listen 127.0.0.1 --port 8188
Nothing leaves this machine.
"""
import json
import os
import sys
import time
import urllib.parse
import urllib.request
import uuid


def _req(url, data=None, headers=None):
    r = urllib.request.Request(url, data=data, headers=headers or {})
    with urllib.request.urlopen(r, timeout=120) as f: return f.read()


def upload(server, path):
    boundary = uuid.uuid4().hex
    name = os.path.basename(path)
    body = (f"--{boundary}\r\nContent-Disposition: form-data; name=\"image\"; filename=\"{name}\"\r\nContent-Type: image/png\r\n\r\n").encode()
    body += open(path, "rb").read() + f"\r\n--{boundary}\r\nContent-Disposition: form-data; name=\"overwrite\"\r\n\r\ntrue\r\n--{boundary}--\r\n".encode()
    return json.loads(_req(server + "/upload/image", body, {"Content-Type": f"multipart/form-data; boundary={boundary}"}))["name"]


def rmbg(server, in_path, out_path, sensitivity=1.0):
    name = upload(server, in_path)
    graph = {
        "1": {"class_type": "LoadImage", "inputs": {"image": name}},
        "2": {"class_type": "BiRefNetRMBG", "inputs": {"image": ["1", 0], "model": "BiRefNet_toonout", "sensitivity": sensitivity, "mask_blur": 0,
                                                         "mask_offset": 0, "invert_output": False, "refine_foreground": False, "background": "Alpha"}},
        "3": {"class_type": "SaveImage", "inputs": {"images": ["2", 2], "filename_prefix": "cmg_refmask"}},
    }
    pid = json.loads(_req(server + "/prompt", json.dumps({"prompt": graph}).encode(), {"Content-Type": "application/json"}))["prompt_id"]
    for _ in range(600):
        h = json.loads(_req(f"{server}/history/{pid}"))
        if pid in h and h[pid].get("outputs"):
            img = h[pid]["outputs"]["3"]["images"][0]
            q = urllib.parse.urlencode({"filename": img["filename"], "subfolder": img["subfolder"], "type": img["type"]})
            open(out_path, "wb").write(_req(f"{server}/view?{q}"))
            return out_path
        if pid in h and h[pid].get("status", {}).get("status_str") == "error":
            raise RuntimeError(json.dumps(h[pid]["status"])[:800])
        time.sleep(0.5)
    raise TimeoutError("ComfyUI did not finish")


if __name__ == "__main__":
    a = sys.argv[1:]
    server = a[a.index("--server") + 1] if "--server" in a else "http://127.0.0.1:8188"
    print(rmbg(server, a[0], a[1]))
