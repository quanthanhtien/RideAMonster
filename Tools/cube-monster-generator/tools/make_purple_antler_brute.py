"""Writes blueprints/examples/purple_antler_brute.json (spec 5.0 flagship: expressive 7-layer face,
wide-spreading antlers, natural block spacing, 60-95 cubes).
Coordinates are LOCAL to the parent, monster faces -Y, +Z up, metres. *_L parts with mirror_x build _R.
Rotation about Y on a left part: negative raises its outer (+X) end; positive tilts its top outward."""
import json
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
parts = []


def c(name, parent, pos, rot, dim, mat, role, mirror=False, dither=None):
    p = {"name": name, "type": "cube", "parent": parent, "position": pos, "rotation": rot, "dimensions": dim, "material": mat, "role": role}
    if mirror: p["mirror_x"] = True
    if dither: p["dither"] = dither
    parts.append(p)


B, H, J, A, L, T = "Pivot_Body", "Pivot_Head", "Pivot_Jaw", "Pivot_Arm_L", "Pivot_Leg_L", "Pivot_Tail"

# ================= HEAD: 7 expressive layers
c("Head_Cranium", H, [0, 0, 0.05], [6, 0, 0], [1.15, 1.05, 0.92], "primary_base", "main_head")
# 1 heavy overhanging brow (scowl: inner ends low)
c("Head_Brow_Ridge", H, [0, -0.54, 0.3], [12, 0, 0], [1.22, 0.36, 0.24], "primary_dark", "brow")
c("Brow_Scowl_L", H, [0.36, -0.68, 0.25], [10, -10, 0], [0.46, 0.2, 0.16], "primary_dark", "brow", True)
# 2 recessed glowing eyes tucked under the brow
c("Eye_L", H, [0.3, -0.6, 0.06], [0, -6, 0], [0.32, 0.07, 0.2], "eye", "eye", True)
c("Pupil_L", H, [0.25, -0.64, 0.05], [0, 0, 0], [0.09, 0.03, 0.15], "mouth", "pupil", True)
# 3 stepped snout + dark nose tip
c("Head_Snout_Upper", H, [0, -0.68, -0.24], [4, 0, 0], [0.72, 0.48, 0.32], "primary_light", "snout")
c("Head_Snout_Front", H, [0, -0.96, -0.22], [4, 0, 0], [0.56, 0.18, 0.26], "primary_light", "snout")
c("Head_Nose_Tip", H, [0, -1.0, -0.08], [4, 0, 0], [0.36, 0.2, 0.14], "mouth", "nose")
c("Mouth_Inner", H, [0, -0.82, -0.42], [0, 0, 0], [0.62, 0.34, 0.1], "mouth", "mouth")
c("Fang_Upper_L", H, [0.2, -0.99, -0.42], [0, 0, -6], [0.08, 0.07, 0.12], "teeth", "tooth", True)
# 6 flared cheek tufts
c("Cheek_Tuft_L", H, [0.64, -0.4, -0.08], [0, -22, -25], [0.42, 0.24, 0.3], "primary_dark", "cheek", True)
c("Cheek_Tuft_Tip_L", H, [0.9, -0.34, 0.0], [0, -32, -35], [0.26, 0.16, 0.2], "primary_light", "cheek", True)
# 7 crown crest down the back of the skull
c("Head_Crest_1", H, [0, -0.12, 0.6], [-10, 0, 0], [0.2, 0.36, 0.24], "secondary", "crest")
c("Head_Crest_2", H, [0, 0.26, 0.5], [-22, 0, 0], [0.24, 0.3, 0.22], "accent_1", "crest")
# 4 jutting underbite jaw (Pivot_Jaw) + 5 upward tusks with outward tilt
c("Jaw_Lower", J, [0, -0.5, -0.12], [-6, 0, 0], [0.84, 0.64, 0.24], "primary_dark", "jaw")
c("Jaw_Chin", J, [0, -0.86, -0.1], [0, 0, 0], [0.62, 0.16, 0.22], "primary_base", "jaw")
c("Tusk_L", J, [0.27, -0.9, 0.11], [-4, 8, 0], [0.12, 0.1, 0.26], "teeth", "tooth", True)
c("Lower_Fang_L", J, [0.1, -0.92, 0.06], [0, 6, 0], [0.07, 0.06, 0.12], "teeth", "tooth", True)

# ================= ANTLERS: spread outward first (~20-35 deg above horizontal), then tines rise
c("Antler_Base_L", H, [0.68, -0.05, 0.52], [0, -20, 0], [0.52, 0.27, 0.27], "secondary", "antler", True)
c("Antler_Beam_L", H, [1.1, -0.05, 0.72], [0, -34, 0], [0.48, 0.24, 0.24], "secondary", "antler", True)
c("Antler_Rise_L", H, [1.36, -0.05, 1.04], [0, 14, 0], [0.22, 0.22, 0.44], "accent_1", "antler", True)
c("Antler_Tip_L", H, [1.44, -0.05, 1.4], [0, 8, 0], [0.18, 0.18, 0.34], "accent_1", "antler", True)
c("Antler_Tine_Front_L", H, [1.04, -0.2, 0.98], [24, 18, 0], [0.17, 0.17, 0.36], "accent_1", "antler", True)
c("Antler_Tine_Back_L", H, [0.8, 0.1, 0.86], [-26, 14, 0], [0.16, 0.16, 0.32], "secondary", "antler", True)

# ================= TORSO: hunched, stepped plates, contrasting spine
c("Torso_Chest", B, [0, -0.2, 0.15], [20, 0, 0], [1.8, 1.3, 1.15], "primary_base", "torso")
c("Torso_Hunch", B, [0, 0.2, 0.62], [28, 0, 0], [1.45, 1.0, 0.6], "primary_light", "torso_detail")
c("Torso_Lower", B, [0, 0.4, -0.3], [8, 0, 0], [1.3, 0.9, 0.7], "primary_base", "torso")
c("Hip_Block", B, [0, 0.3, -0.6], [0, 0, 0], [1.15, 0.8, 0.36], "primary_dark", "torso")
c("Torso_Belly", B, [0, -0.86, -0.12], [16, 0, 0], [0.95, 0.12, 0.7], "primary_dark", "belly")
c("Chest_Plate_L", B, [0.46, -0.9, 0.3], [20, 0, 10], [0.55, 0.12, 0.42], "primary_light", "torso_detail", True)
for i, (y, z, s) in enumerate([(-0.32, 1.02, 0.32), (0.06, 1.08, 0.38), (0.42, 0.96, 0.36), (0.7, 0.7, 0.3), (0.76, 0.18, 0.26)]):
    c(f"Spine_Ridge_{i + 1}", B, [0, y, z], [-22 - i * 5, 0, 0], [0.18 if i % 2 == 0 else 0.22, s, s * 0.9], "secondary" if i % 2 == 0 else "accent_1", "spine")

# ================= ARMS: compact shoulder -> heavy flared forearm -> wide fist, scattered yellow studs
c("Shoulder_L", A, [0.08, 0, 0], [0, -15, 0], [0.62, 0.66, 0.6], "primary_light", "shoulder", True)
c("Shoulder_Stud_L", A, [0.12, 0, 0.36], [0, -15, 45], [0.24, 0.24, 0.14], "accent_2", "stud", True)
c("UpperArm_L", A, [0.24, -0.06, -0.42], [-15, -14, 0], [0.48, 0.52, 0.52], "primary_base", "upper_arm", True)
c("Forearm_L", A, [0.4, -0.3, -1.0], [-25, -6, 0], [0.84, 0.86, 0.7], "primary_base", "forearm", True)
c("Forearm_Plate_L", A, [0.4, -0.76, -0.94], [-25, 0, 0], [0.6, 0.1, 0.46], "primary_light", "forearm", True)
c("Forearm_Stud_L", A, [0.86, -0.3, -0.92], [45, 0, 0], [0.1, 0.22, 0.22], "accent_2", "stud", True)
c("Wrist_Cuff_L", A, [0.42, -0.44, -1.3], [-15, 0, 0], [0.98, 0.96, 0.18], "secondary", "arm_segment", True)
c("Fist_L", A, [0.44, -0.5, -1.45], [-10, 0, 0], [0.86, 0.84, 0.5], "primary_dark", "fist", True)
for k, x in zip("ABC", (0.18, 0.44, 0.7)):
    c(f"Claw_{k}_L", A, [x, -0.98, -1.6], [-30, 0, 0], [0.16, 0.24, 0.26], "accent_1", "claw", True)
c("Thumb_Claw_L", A, [0.04, -0.78, -1.5], [-20, 0, 25], [0.16, 0.22, 0.22], "accent_1", "claw", True)

# ================= LEGS: wide-set (14 deg outward), bent, clawed feet
c("Thigh_L", L, [0.1, 0, -0.1], [-20, 0, -14], [0.56, 0.62, 0.48], "primary_base", "thigh", True)
c("Shin_L", L, [0.17, -0.08, -0.42], [15, 0, -12], [0.46, 0.5, 0.42], "primary_dark", "shin", True)
c("Foot_L", L, [0.21, -0.2, -0.62], [0, 0, 0], [0.62, 0.76, 0.16], "primary_dark", "foot", True)
for k, x in zip("ABC", (0.03, 0.21, 0.39)):
    c(f"Toe_Claw_{k}_L", L, [x, -0.62, -0.63], [-15, 0, 0], [0.15, 0.18, 0.14], "accent_1", "claw", True)

# ================= TAIL: short, upturned
c("Tail_Seg_1", T, [0, 0.05, -0.05], [-30, 0, 0], [0.45, 0.5, 0.4], "primary_base", "tail")
c("Tail_Seg_2", T, [0, 0.36, 0.12], [-45, 0, 0], [0.34, 0.4, 0.3], "primary_dark", "tail")
c("Tail_Tip", T, [0, 0.55, 0.33], [-60, 0, 0], [0.24, 0.3, 0.22], "accent_1", "tail")

bp = {
    "schema_version": 2,
    "id": "purple_antler_brute",
    "name": "Purple Antler Brute",
    "description": "A bulky hunched purple cube beast with a fierce overhanging brow, glowing yellow eyes, protruding snout with upward lower tusks, flared cheek tufts, wide-spreading cyan antlers, heavy forearms with yellow studs, and cyan claws.",
    "style": "roblox_simulator_cube_monster",
    "geometry_mode": "cube_only",
    "cube_count_min": 45,
    "cube_count_target": 90,
    "cube_count_max": 115,
    "body_plan": "hunched_brawler_creature",
    "reference": "references/style_reference.png",
    "colors": {"primary_base": "#6B38F5", "primary_light": "#8C61FF", "primary_dark": "#441BB0", "secondary": "#24B8FF",
               "accent_1": "#7CEEFF", "accent_2": "#FFD91A", "eye": "#FFF000", "mouth": "#1A0E30", "teeth": "#FFFDF7"},
    "pivots": [
        {"name": "Pivot_Body", "parent": "Monster_Root", "position": [0, 0, 1.15]},
        {"name": "Pivot_Head", "parent": "Pivot_Body", "position": [0, -0.95, 0.5]},
        {"name": "Pivot_Jaw", "parent": "Pivot_Head", "position": [0, -0.25, -0.35]},
        {"name": "Pivot_Arm_L", "parent": "Pivot_Body", "position": [1.05, -0.15, 0.3], "mirror_x": True},
        {"name": "Pivot_Leg_L", "parent": "Pivot_Body", "position": [0.68, 0.15, -0.35], "mirror_x": True},
        {"name": "Pivot_Tail", "parent": "Pivot_Body", "position": [0, 0.85, -0.15]},
    ],
    "parts": parts,
}
path = os.path.join(ROOT, "blueprints", "examples", "purple_antler_brute.json")
with open(path, "w", encoding="utf-8") as f: json.dump(bp, f, indent=2)
print(path, "cubes after mirroring:", sum(2 if p.get("mirror_x") else 1 for p in parts))
