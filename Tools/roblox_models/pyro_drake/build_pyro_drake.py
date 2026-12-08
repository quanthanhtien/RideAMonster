"""Pyro Drake (spec: Google Doc "TÀI LIỆU ĐẶC TẢ DỰNG MODEL 3D ROBLOX: PYRO DRAKE", 24/11/2026) -> Roblox Luau Command Bar script.

    python -I -X utf8 build_pyro_drake.py

One data source for everything: every part's world CFrame is computed HERE in Roblox space (+X right, +Y up, -Z front,
studs), then
  PyroDrake_CommandBar.luau   the script to paste into the Roblox Studio Command Bar (creates Workspace.PyroDrake)
  parts.json                  the same parts (for the checks and the Blender preview)
  check_report.json           ground contact, X-symmetry, bounding box vs spec, every sub-part touching its module's main part
Rotations use Roblox Orientation order (YXZ, degrees); right-side parts mirror their left twin exactly (S @ R @ S).
Spec deviations (each one only to stop a part floating, a part being invisible, or the model falling) are listed in
FIXES and in the report.
"""
import json
import math
import os

import numpy as np

OUT = os.path.dirname(os.path.abspath(__file__))
C = {"PRIMARY_RED": "#B83227", "SECONDARY_ORANGE": "#EA6A20", "ACCENT_GOLD": "#F7B538", "CORE_NEON": "#FFE64D", "DARK_CLAW": "#6E1D17",
     "WHITE": "#FFFFFF"}
FIXES = [
    "Forearm_Front: size Y 2.0 -> 2.4, centre Y 2.0 -> 1.8 (spec leaves a 0.2 stud gap between forearm bottom Y 1.0 and paw top Y 0.8)",
    "Forehead_Horn base: centre Y 9.3 -> 9.15 (spec base starts 0.1 stud ABOVE the cranium top Y 8.8 = floating)",
    "Fangs: Z -5.4 -> -6.05 and Y 6.8 -> 6.55 (at the spec position they are completely inside the snout / jaw = invisible)",
    "Claws: centre Y 0.22 -> 0.225 so their bottom sits exactly on Y = 0 (spec 0.22 dips 0.005 below the ground)",
    "HumanoidRootPart stays Anchored: with every part unanchored AND CanCollide = false (spec) the model falls through the baseplate; set ANCHOR_ROOT = false in the script if a Humanoid / controller holds it",
    "Wing bone 2 direction and feather fan angles are not numeric in the spec: chosen so the wing tips reach about X +-7 and the wing top about Y 11 (spec bbox 14 x 11.5) like the front / back views",
    "Chest armour gold rim: a 0.1 stud wider gold backing plate behind each orange plate (spec: 'viền mỏng 0.1 stud')",
    "Shoulder / thigh top: thin SECONDARY_ORANGE plate on the top face (spec: 'mặt trên dán mảng SECONDARY_ORANGE', 'khớp vai/đùi' orange)",
]


def rot_yxz(deg):
    """Roblox Orientation (X, Y, Z degrees) -> 3x3 (R = Ry @ Rx @ Rz)."""
    x, y, z = (math.radians(a) for a in deg)
    Rx = np.array([[1, 0, 0], [0, math.cos(x), -math.sin(x)], [0, math.sin(x), math.cos(x)]])
    Ry = np.array([[math.cos(y), 0, math.sin(y)], [0, 1, 0], [-math.sin(y), 0, math.cos(y)]])
    Rz = np.array([[math.cos(z), -math.sin(z), 0], [math.sin(z), math.cos(z), 0], [0, 0, 1]])
    return Ry @ Rx @ Rz


S = np.diag([-1.0, 1.0, 1.0])
parts = []


def part(name, module, size, pos, color, rot=(0, 0, 0), material="SmoothPlastic", main=False, R=None, mirror=False):
    """Left-side parts (X < 0) with mirror=True also create the right twin (X > 0) by S @ R @ S."""
    R = rot_yxz(rot) if R is None else R
    p = {"name": name, "module": module, "size": list(map(float, size)), "pos": [float(v) for v in pos], "R": R.tolist(), "color": color,
         "material": material, "main": main}
    parts.append(p)
    if mirror:
        q = dict(p, name=name.replace("Left", "Right").replace("_L", "_R"), module=module.replace("Left", "Right"),
                 pos=[-p["pos"][0], p["pos"][1], p["pos"][2]], R=(S @ R @ S).tolist())
        parts.append(q)
    return p


def seg_R(a, b, width_axis):
    """Rotation for a box whose local Z runs along a->b, local X as close as possible to width_axis."""
    z = np.array(b, float) - np.array(a, float); z /= np.linalg.norm(z)
    x = np.array(width_axis, float); x = x - x.dot(z) * z; x /= np.linalg.norm(x)
    y = np.cross(z, x)
    return np.column_stack([x, y, z])


def seg(name, module, a, b, cross, color, width_axis=(1, 0, 0), material="SmoothPlastic", main=False, mirror=False):
    a, b = np.array(a, float), np.array(b, float)
    L = float(np.linalg.norm(b - a))
    return part(name, module, (cross[0], cross[1], L), (a + b) / 2, color, R=seg_R(a, b, width_axis), material=material, main=main, mirror=mirror)


# ---------------------------------------------------------------- Module A: Torso
T = "Torso"
part("Torso_Main", T, (3.4, 3.2, 5.2), (0, 4.5, 0), C["PRIMARY_RED"], main=True)
part("Neck_Base", T, (2.6, 2.4, 2.2), (0, 5.8, -2.2), C["PRIMARY_RED"], rot=(15, 0, 0))
for i, y in enumerate((3.8, 4.4, 5.0)):
    part(f"Chest_Armor_Rim_{i + 1}", T, (2.6, 0.9, 0.3), (0, y, -2.62), C["ACCENT_GOLD"])
    part(f"Chest_Armor_{i + 1}", T, (2.4, 0.7, 0.4), (0, y, -2.7), C["SECONDARY_ORANGE"])
part("Chest_Core", T, (1.4, 1.5, 0.35), (0, 4.8, -2.85), C["CORE_NEON"], material="Neon")
for i, (y, z) in enumerate(((6.3, -1.2), (6.3, 0.2), (6.1, 1.6))):
    part(f"Spine_Plate_{i + 1}", T, (0.8, 0.6, 1.0), (0, y, z), C["SECONDARY_ORANGE"])

# ---------------------------------------------------------------- Module B: Head
Hd = "Head"
part("Cranium", Hd, (3.4, 2.4, 3.0), (0, 7.6, -3.4), C["PRIMARY_RED"], main=True)
part("Snout_Upper", Hd, (2.6, 1.3, 2.0), (0, 7.2, -5.2), C["PRIMARY_RED"])
part("Nostril_L", Hd, (0.3, 0.3, 0.1), (-0.6, 7.2, -6.22), C["DARK_CLAW"], mirror=True)
part("Jaw_Lower", Hd, (2.4, 0.8, 3.6), (0, 6.3, -4.3), C["SECONDARY_ORANGE"])
part("Fang_L", Hd, (0.25, 0.4, 0.25), (-1.0, 6.55, -6.05), C["WHITE"], mirror=True)
part("Eye_L", Hd, (0.7, 0.65, 0.3), (-1.35, 7.6, -4.85), C["CORE_NEON"], rot=(0, 12, -5), material="Neon", mirror=True)
hornR = rot_yxz((-15, 0, 0))
hb = np.array([0, 9.15, -4.2])
part("Forehead_Horn_Base", Hd, (0.8, 0.8, 0.8), hb, C["ACCENT_GOLD"], R=hornR)
part("Forehead_Horn_Tip", Hd, (0.55, 1.0, 0.55), hb + hornR @ np.array([0, 0.85, 0]), C["CORE_NEON"], R=hornR, material="Neon")
bR = rot_yxz((35, 15, 0))
bc = np.array([-1.2, 9.1, -2.4])
part("Back_Horn_Root_L", Hd, (0.6, 0.85, 0.6), bc + bR @ np.array([0, -0.4, 0]), C["PRIMARY_RED"], R=bR, mirror=True)
part("Back_Horn_Tip_L", Hd, (0.6, 0.8, 0.6), bc + bR @ np.array([0, 0.4, 0]), C["ACCENT_GOLD"], R=bR, mirror=True)
for i, y in enumerate((7.2, 7.7, 8.2)):
    part(f"Cheek_Fin_{i + 1}_L", Hd, (0.6, 0.4, 1.1), (-1.9, y, -2.6), C["SECONDARY_ORANGE"], mirror=True)

# ---------------------------------------------------------------- Module C: legs
FL = "FrontLeftLeg"
part("Shoulder_Block_L", FL, (1.4, 1.8, 1.6), (-2.1, 3.8, -1.6), C["PRIMARY_RED"], main=True, mirror=True)
part("Shoulder_Top_L", FL, (1.42, 0.12, 1.62), (-2.1, 4.71, -1.6), C["SECONDARY_ORANGE"], mirror=True)
part("Forearm_Front_L", FL, (1.2, 2.4, 1.3), (-2.1, 1.8, -1.6), C["PRIMARY_RED"], mirror=True)
part("Paw_Front_L", FL, (1.5, 0.8, 1.8), (-2.1, 0.4, -1.8), C["PRIMARY_RED"], mirror=True)
for k, dx in enumerate((-0.45, 0.0, 0.45)):
    part(f"Claw_Front_{k + 1}_L", FL, (0.35, 0.45, 0.5), (-2.1 + dx, 0.225, -2.8), C["DARK_CLAW"], mirror=True)
BL = "BackLeftLeg"
part("Thigh_Block_L", BL, (1.5, 2.2, 2.0), (-2.1, 3.5, 1.8), C["PRIMARY_RED"], main=True, mirror=True)
part("Thigh_Top_L", BL, (1.52, 0.12, 2.02), (-2.1, 4.61, 1.8), C["SECONDARY_ORANGE"], mirror=True)
part("Shin_L", BL, (1.2, 1.8, 1.3), (-2.1, 1.6, 2.2), C["PRIMARY_RED"], mirror=True)
part("Paw_Back_L", BL, (1.5, 0.8, 1.8), (-2.1, 0.4, 1.9), C["PRIMARY_RED"], mirror=True)
for k, dx in enumerate((-0.45, 0.0, 0.45)):
    part(f"Claw_Back_{k + 1}_L", BL, (0.35, 0.45, 0.5), (-2.1 + dx, 0.225, 0.85), C["DARK_CLAW"], mirror=True)

# ---------------------------------------------------------------- Module D: wings (left built, right mirrored)
W = "LeftWing"
P0 = np.array([-1.6, 5.8, -0.5])
P1 = P0 + 2.4 * np.array([-math.cos(math.radians(40)), math.sin(math.radians(40)), 0.0])      # up and out at 40 deg
d2 = np.array([-0.45, 0.86, 0.2]); d2 /= np.linalg.norm(d2)          # wing bone rises to the wing top (Y ~11.5)                                # out, up and back
P2 = P1 + 4.5 * d2
seg("Wing_Arm1_L", W, P0, P1, (0.7, 0.7), C["PRIMARY_RED"], width_axis=(0, 0, 1), main=True, mirror=True)
seg("Wing_Arm2_L", W, P1 - 0.3 * d2, P2, (0.6, 0.6), C["PRIMARY_RED"], width_axis=(0, 0, 1), mirror=True)
lengths = (4.8, 4.4, 3.9, 3.4, 2.8, 2.2)                     # outer -> inner
ts = (1.0, 0.85, 0.7, 0.55, 0.4, 0.25)
outer, inner = np.array([-0.36, -0.92, 0.18]), np.array([0.02, -0.96, 0.26])   # one fan-shaped panel hanging under the bone
for i, (L, t) in enumerate(zip(lengths, ts)):
    k = i / 5
    d = (1 - k) * outer + k * inner; d /= np.linalg.norm(d)
    a = P1 + t * (P2 - P1) - d * 0.25                         # root sunk into the bone
    cuts = (0.0, 0.40, 0.75, 1.0)
    for j, (c0, c1, col) in enumerate(zip(cuts[:-1], cuts[1:], (C["PRIMARY_RED"], C["SECONDARY_ORANGE"], C["ACCENT_GOLD"]))):
        seg(f"Feather_{i + 1}_{('Base', 'Mid', 'Tip')[j]}_L", W, a + d * L * c0, a + d * L * c1 + d * (0.02 if j < 2 else 0), (0.6, 0.35),
            col, width_axis=d2, mirror=True)

# ---------------------------------------------------------------- Module E: tail
Tl = "Tail"
segs = [((2.0, 1.8, 1.4), (0, 4.2, 3.1), "SECONDARY_ORANGE"), ((1.6, 1.4, 1.3), (0, 4.3, 4.2), "SECONDARY_ORANGE"),
        ((1.2, 1.1, 1.2), (0, 4.6, 5.2), "ACCENT_GOLD"), ((0.9, 0.9, 1.1), (0, 5.0, 6.1), "ACCENT_GOLD")]
for i, (sz, ps, belly) in enumerate(segs):
    part(f"Tail_Seg_{i + 1}", Tl, sz, ps, C["PRIMARY_RED"], main=(i == 0))
    part(f"Tail_Belly_{i + 1}", Tl, (sz[0] * 0.85, 0.2, sz[2] * 0.9), (0, ps[1] - sz[1] / 2 + 0.05, ps[2]), C[belly])
fc = np.array([0, 5.4, 6.8]); fR = rot_yxz((15, 0, 0))
part("Tail_Flame_Core", Tl, (1.1, 1.6, 1.1), fc, C["CORE_NEON"], R=fR, material="Neon")
for i, (off, col) in enumerate((((0.6, 0.3, 0.0), "ACCENT_GOLD"), ((-0.6, 0.3, 0.0), "ACCENT_GOLD"), ((0.0, 0.85, 0.2), "CORE_NEON"),
                                ((0.45, -0.4, 0.35), "SECONDARY_ORANGE"), ((-0.45, -0.4, 0.35), "SECONDARY_ORANGE"))):
    part(f"Tail_Spark_{i + 1}", Tl, (0.4, 0.4, 0.4), fc + fR @ np.array(off), C[col], R=fR, material="Neon")

MOTORS = [("RootJoint", "HumanoidRootPart", "Torso_Main", (0, 4.5, 0)), ("Neck", "Torso_Main", "Cranium", (0, 6.8, -2.8)),
          ("LeftShoulder", "Torso_Main", "Shoulder_Block_L", (-2.1, 3.8, -1.6)), ("RightShoulder", "Torso_Main", "Shoulder_Block_R", (2.1, 3.8, -1.6)),
          ("LeftHip", "Torso_Main", "Thigh_Block_L", (-2.1, 3.5, 1.8)), ("RightHip", "Torso_Main", "Thigh_Block_R", (2.1, 3.5, 1.8)),
          ("LeftWingJoint", "Torso_Main", "Wing_Arm1_L", (-1.6, 5.8, -0.5)), ("RightWingJoint", "Torso_Main", "Wing_Arm1_R", (1.6, 5.8, -0.5)),
          ("TailJoint", "Torso_Main", "Tail_Seg_1", (0, 4.2, 2.6))]
FOLDER = {"Torso": ("Torso", None), "Head": ("Head", None), "FrontLeftLeg": ("FrontLegs", "FrontLeftLeg"), "FrontRightLeg": ("FrontLegs", "FrontRightLeg"),
          "BackLeftLeg": ("BackLegs", "BackLeftLeg"), "BackRightLeg": ("BackLegs", "BackRightLeg"), "LeftWing": ("Wings", "LeftWing"),
          "RightWing": ("Wings", "RightWing"), "Tail": ("Tail", None)}


# ---------------------------------------------------------------- checks
def corners(p):
    R, h, c = np.array(p["R"]), np.array(p["size"]) / 2, np.array(p["pos"])
    return np.array([c + R @ (h * [sx, sy, sz]) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)])


def sat_overlap(a, b):
    """Smallest projection overlap of two oriented boxes over the 15 SAT axes (> 0 = touching / overlapping)."""
    Ra, Rb = np.array(a["R"]), np.array(b["R"]); ha, hb = np.array(a["size"]) / 2, np.array(b["size"]) / 2
    t = np.array(b["pos"]) - np.array(a["pos"])
    axes = [Ra[:, i] for i in range(3)] + [Rb[:, i] for i in range(3)] + [np.cross(Ra[:, i], Rb[:, j]) for i in range(3) for j in range(3)]
    best = 1e9
    for ax in axes:
        n = np.linalg.norm(ax)
        if n < 1e-9: continue
        ax = ax / n
        ra = sum(ha[i] * abs(Ra[:, i].dot(ax)) for i in range(3)); rb = sum(hb[i] * abs(Rb[:, i].dot(ax)) for i in range(3))
        best = min(best, ra + rb - abs(t.dot(ax)))
    return best


allc = np.concatenate([corners(p) for p in parts])
lo, hi = allc.min(0), allc.max(0)
by = {p["name"]: p for p in parts}
mains = {p["module"]: p for p in parts if p["main"]}
float_parts = []
for p in parts:
    if p["main"]: continue
    if sat_overlap(p, mains[p["module"]]) > 0.001: continue
    # chain contact: touching any other part of the same module that is connected
    if not any(sat_overlap(p, q) > 0.001 for q in parts if q is not p and q["module"] == p["module"]): float_parts.append(p["name"])
asym = []
for p in parts:
    if p["pos"][0] < -1e-6:
        twin = next((q for q in parts if abs(q["pos"][0] + p["pos"][0]) < 1e-6 and abs(q["pos"][1] - p["pos"][1]) < 1e-6 and abs(q["pos"][2] - p["pos"][2]) < 1e-6
                     and np.allclose(np.array(q["R"]), S @ np.array(p["R"]) @ S, atol=1e-6)), None)
        if twin is None: asym.append(p["name"])
visual_chain = {"Cranium-Neck_Base": round(sat_overlap(by["Cranium"], by["Neck_Base"]), 3),
                "Neck_Base-Torso_Main": round(sat_overlap(by["Neck_Base"], by["Torso_Main"]), 3)}
mod_contact = {}
for name, p0, p1, piv in MOTORS:
    if p0 == "HumanoidRootPart": continue
    mod_contact[name] = round(sat_overlap(by[p0], by[p1]), 3)
foot_bottoms = {p["name"]: round(float(corners(p)[:, 1].min()), 4) for p in parts if p["name"].startswith(("Paw", "Claw"))}
report = {"parts": len(parts), "bbox_min": lo.round(3).tolist(), "bbox_max": hi.round(3).tolist(),
          "size": {"height_Y": round(float(hi[1] - lo[1]), 3), "wingspan_X": round(float(hi[0] - lo[0]), 3), "length_Z": round(float(hi[2] - lo[2]), 3)},
          "spec_size": {"height_Y": 11.5, "wingspan_X": 14.0, "length_Z": 13.5},
          "ground_min_Y": round(float(lo[1]), 4), "paw_and_claw_bottoms": foot_bottoms,
          "left_parts_without_exact_mirror_twin": asym, "sub_parts_not_touching_their_module": float_parts,
          "motor_part_overlap_studs": mod_contact, "neck_bridge_overlap_studs": visual_chain, "fixes_vs_spec": FIXES}
json.dump(parts, open(os.path.join(OUT, "parts.json"), "w"), indent=1)
json.dump(report, open(os.path.join(OUT, "check_report.json"), "w", encoding="utf-8"), indent=2, ensure_ascii=False)


# ---------------------------------------------------------------- Luau
def cf(p):
    R, c = np.array(p["R"]), p["pos"]
    vals = [c[0], c[1], c[2], R[0, 0], R[0, 1], R[0, 2], R[1, 0], R[1, 1], R[1, 2], R[2, 0], R[2, 1], R[2, 2]]
    return "CFrame.new(" + ", ".join(f"{v:.5f}".rstrip("0").rstrip(".") if abs(v) > 1e-9 else "0" for v in vals) + ")"


def hx(h): return f'Color3.fromHex("{h}")'


lines = []
A = lines.append
A("--[[ PYRO DRAKE - Roblox Studio Command Bar script")
A("  Generated from the Pyro Drake spec (Google Doc, 24/11/2026) by Tools/roblox_models/pyro_drake/build_pyro_drake.py.")
A("  Coordinates: +X right, +Y up, -Z front (LookVector), studs. Paws stand on Y = 0; Torso_Root / HumanoidRootPart at (0, 4.5, 0).")
A("  Structure: Model PyroDrake > folders Torso, Head, FrontLegs{FrontLeftLeg,FrontRightLeg}, BackLegs{BackLeftLeg,BackRightLeg},")
A("             Wings{LeftWing,RightWing}, Tail. Sub-parts are WeldConstraint'ed to their module's main part; 9 Motor6D from")
A("             HumanoidRootPart / Torso_Main to the module main parts at the spec pivots (section 5).")
A("  Small deviations from the spec (only to avoid floating / invisible parts or the model falling):")
for f in FIXES: A("    - " + f)
A("]]")
A("")
A("local ANCHOR_ROOT = true   -- keep HumanoidRootPart anchored (all parts are CanCollide = false, an unanchored model would fall through the floor)")
A("")
A('local old = workspace:FindFirstChild("PyroDrake")')
A("if old then old:Destroy() end")
A("")
A('local model = Instance.new("Model")')
A('model.Name = "PyroDrake"')
A("")
A("local folders = {}")
A("local function folder(name, parentName)")
A("\tlocal key = (parentName and (parentName .. '/') or '') .. name")
A("\tif folders[key] then return folders[key] end")
A("\tlocal f")
A("\tif parentName then")
A('\t\tf = Instance.new("Model")   -- left / right sub-module (a Model so it can have its own pivot)')
A("\t\tf.Parent = folder(parentName)")
A("\telse")
A('\t\tf = Instance.new("Folder")')
A("\t\tf.Parent = model")
A("\tend")
A("\tf.Name = name")
A("\tfolders[key] = f")
A("\treturn f")
A("end")
A("")
A("local made = {}")
A("local function mk(name, folderName, subName, size, cframe, color, material)")
A('\tlocal p = Instance.new("Part")')
A("\tp.Name = name")
A("\tp.Size = size")
A("\tp.CFrame = cframe")
A("\tp.Color = color")
A("\tp.Material = material")
A("\tp.TopSurface = Enum.SurfaceType.Smooth")
A("\tp.BottomSurface = Enum.SurfaceType.Smooth")
A("\tp.Anchored = true          -- anchored while building, released at the end")
A("\tp.CanCollide = false")
A("\tp.CastShadow = material ~= Enum.Material.Neon")
A("\tp.Parent = folder(subName or folderName, subName and folderName or nil)")
A("\tmade[name] = p")
A("\treturn p")
A("end")
A("")
A("local SP, NEON = Enum.Material.SmoothPlastic, Enum.Material.Neon")
A("")
A("-- HumanoidRootPart (invisible, PrimaryPart)")
A('local root = Instance.new("Part")')
A('root.Name = "HumanoidRootPart"')
A("root.Size = Vector3.new(2, 2, 2)")
A("root.CFrame = CFrame.new(0, 4.5, 0)")
A("root.Transparency = 1")
A("root.CanCollide = false")
A("root.Anchored = true")
A("root.Parent = model")
A("model.PrimaryPart = root")
A("")
for module in ("Torso", "Head", "FrontLeftLeg", "FrontRightLeg", "BackLeftLeg", "BackRightLeg", "LeftWing", "RightWing", "Tail"):
    fol, sub = FOLDER[module]
    A(f"-- ===== {module}")
    for p in [q for q in parts if q["module"] == module]:
        sz = "Vector3.new(" + ", ".join(f"{v:.3f}".rstrip("0").rstrip(".") for v in p["size"]) + ")"
        mat = "NEON" if p["material"] == "Neon" else "SP"
        subs = f'"{sub}"' if sub else "nil"
        A(f'mk("{p["name"]}", "{fol}", {subs}, {sz}, {cf(p)}, {hx(p["color"])}, {mat})')
    A("")
A("-- ===== internal welds: every sub-part -> its module's main part")
mods = {}
for p in parts: mods.setdefault(p["module"], []).append(p)
A("local function weld(a, b)")
A('\tlocal w = Instance.new("WeldConstraint")')
A("\tw.Part0 = a")
A("\tw.Part1 = b")
A("\tw.Parent = b")
A("end")
for module, lst in mods.items():
    main = next(p for p in lst if p["main"])["name"]
    names = ", ".join(f'"{p["name"]}"' for p in lst if not p["main"])
    A(f'for _, n in ipairs({{{names}}}) do weld(made["{main}"], made[n]) end')
A("")
A("-- ===== Motor6D joints at the spec pivots (section 5)")
A("local function motor(name, part0, part1, pivot)")
A('\tlocal m = Instance.new("Motor6D")')
A("\tm.Name = name")
A("\tm.Part0 = part0")
A("\tm.Part1 = part1")
A("\tm.C0 = part0.CFrame:Inverse() * pivot")
A("\tm.C1 = part1.CFrame:Inverse() * pivot")
A("\tm.Parent = part0")
A("end")
for name, p0, p1, piv in MOTORS:
    a = "root" if p0 == "HumanoidRootPart" else f'made["{p0}"]'
    A(f'motor("{name}", {a}, made["{p1}"], CFrame.new({piv[0]}, {piv[1]}, {piv[2]}))')
A("")
A("-- ===== release (spec: parts unanchored, CanCollide = false)")
A("for _, p in pairs(made) do p.Anchored = false end")
A("root.Anchored = ANCHOR_ROOT")
A("model.Parent = workspace")
A(f'print("PyroDrake built: {len(parts)} parts + HumanoidRootPart, 9 Motor6D")')
open(os.path.join(OUT, "PyroDrake_CommandBar.luau"), "w", encoding="utf-8").write("\n".join(lines) + "\n")
print(json.dumps({k: v for k, v in report.items() if k != "fixes_vs_spec"}, indent=1, ensure_ascii=False))
