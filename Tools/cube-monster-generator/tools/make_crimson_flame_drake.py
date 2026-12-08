"""Writes blueprints/examples/crimson_flame_drake.json (spec 4.0 quadruped dragon example).
Coordinates are LOCAL to the parent, monster faces -Y, +Z up, metres. *_L parts with mirror_x build _R.
Front legs use Pivot_Arm_L/R, hind legs Pivot_Leg_L/R (required pivot names), wings Pivot_Wing_L/R."""
import json
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
parts = []


def c(name, parent, pos, rot, dim, mat, role, mirror=False, dither=None):
    p = {"name": name, "type": "cube", "parent": parent, "position": pos, "rotation": rot, "dimensions": dim, "material": mat, "role": role}
    if mirror: p["mirror_x"] = True
    if dither: p["dither"] = dither
    parts.append(p)


B, H, J, A, L, T, W = "Pivot_Body", "Pivot_Head", "Pivot_Jaw", "Pivot_Arm_L", "Pivot_Leg_L", "Pivot_Tail", "Pivot_Wing_L"

# ---- body: chest high at the front, layered back plates, cream belly scales
c("Torso_Chest", B, [0, -0.6, 0.1], [-8, 0, 0], [1.95, 1.32, 1.5], "primary_base", "torso", dither={"faces": ["left", "right", "front"], "count": 3})
c("Torso_Belly", B, [0, 0.1, -0.05], [3, 0, 0], [1.45, 1.1, 1.0], "primary_base", "torso")
c("Torso_Hip", B, [0, 0.72, 0.0], [6, 0, 0], [1.3, 0.85, 0.9], "primary_dark", "torso")
c("Back_Plate_Front", B, [0, -0.55, 0.86], [-8, 0, 0], [1.5, 1.0, 0.2], "primary_light", "torso_detail")
c("Back_Plate_Rear", B, [0, 0.45, 0.52], [6, 0, 0], [1.15, 0.9, 0.18], "primary_light", "torso_detail")
c("Belly_Scale_1", B, [0, -0.62, -0.62], [-8, 0, 0], [1.1, 0.9, 0.14], "accent_2", "belly")
c("Belly_Scale_2", B, [0, 0.15, -0.56], [3, 0, 0], [0.95, 0.8, 0.12], "accent_2", "belly")
c("Side_Scale_L", B, [0.74, 0.1, 0.1], [0, 0, 5], [0.14, 0.8, 0.6], "primary_dark", "torso_detail", True)
# neck: three angled segments rising forward
c("Neck_Seg_1", B, [0, -1.1, 0.35], [-35, 0, 0], [1.0, 0.75, 0.85], "primary_base", "neck")
c("Neck_Seg_2", B, [0, -1.4, 0.65], [-45, 0, 0], [0.9, 0.7, 0.75], "primary_base", "neck")
c("Neck_Seg_3", B, [0, -1.7, 0.9], [-30, 0, 0], [0.82, 0.65, 0.7], "primary_light", "neck")
c("Neck_Belly_1", B, [0, -1.36, 0.2], [-40, 0, 0], [0.7, 0.22, 0.6], "accent_2", "belly")
c("Neck_Belly_2", B, [0, -1.67, 0.5], [-45, 0, 0], [0.6, 0.2, 0.55], "accent_2", "belly")
# dorsal spikes from the neck to the hips, leaning back, alternating flame colours
for i, (y, top, s) in enumerate([(-1.68, 1.28, 0.3), (-1.32, 1.02, 0.34), (-0.85, 0.96, 0.42), (-0.35, 0.94, 0.48),
                                 (0.15, 0.62, 0.46), (0.55, 0.6, 0.4), (0.95, 0.5, 0.34)]):
    S = s * 1.5
    c(f"Dorsal_Spike_{i + 1}", B, [0, y, top + 0.2 * S], [-25, 0, 0], [0.21 if i % 2 == 0 else 0.26, S * 0.8, S], "secondary" if i % 2 == 0 else "accent_1", "spine")

# ---- wings: small folded cube wings
c("Wing_Arm_L", W, [0.3, 0.1, 0.15], [0, -25, 15], [0.7, 0.18, 0.18], "primary_dark", "wing", True)
c("Wing_Membrane_1_L", W, [0.42, 0.3, 0.02], [0, -20, 10], [0.8, 0.6, 0.1], "secondary", "wing", True)
c("Wing_Membrane_2_L", W, [0.56, 0.44, 0.02], [0, -18, 15], [0.55, 0.5, 0.1], "accent_1", "wing", True)
c("Wing_Claw_L", W, [0.56, 0.1, 0.36], [0, -30, 0], [0.14, 0.14, 0.22], "accent_2", "claw", True)

# ---- head
c("Head_Skull", H, [0, -0.15, 0.1], [5, 0, 0], [0.8, 0.75, 0.6], "primary_base", "main_head")
c("Head_Brow", H, [0, -0.42, 0.36], [-10, 0, 0], [0.85, 0.25, 0.16], "primary_dark", "brow")
c("Snout", H, [0, -0.65, 0.0], [0, 0, 0], [0.6, 0.65, 0.35], "primary_light", "snout")
c("Snout_Top", H, [0, -0.6, 0.2], [-8, 0, 0], [0.45, 0.55, 0.12], "primary_base", "snout")
c("Nostril_L", H, [0.14, -0.975, 0.1], [0, 0, 0], [0.08, 0.04, 0.06], "mouth", "nose", True)
c("Eye_L", H, [0.33, -0.48, 0.22], [0, -10, 0], [0.24, 0.06, 0.18], "eye", "eye", True)
c("Pupil_L", H, [0.31, -0.515, 0.21], [0, 0, 0], [0.07, 0.03, 0.14], "mouth", "pupil", True)
c("Cheek_Spike_L", H, [0.46, -0.05, 0.0], [0, -18, -30], [0.3, 0.14, 0.14], "secondary", "cheek", True)
c("Horn_Base_L", H, [0.25, 0.1, 0.42], [-35, 15, 0], [0.18, 0.18, 0.3], "accent_2", "horn", True)
c("Horn_Mid_L", H, [0.3, 0.27, 0.62], [-55, 15, 0], [0.15, 0.15, 0.3], "accent_2", "horn", True)
c("Horn_Tip_L", H, [0.33, 0.47, 0.75], [-75, 10, 0], [0.11, 0.11, 0.24], "accent_1", "horn", True)
c("Head_Crest", H, [0, 0.15, 0.42], [-20, 0, 0], [0.12, 0.35, 0.3], "secondary", "crest")
c("Fang_L", H, [0.2, -0.88, -0.22], [0, -6, 0], [0.07, 0.06, 0.14], "teeth", "tooth", True)
# jaw, slightly open
c("Jaw_Lower", J, [0, -0.3, 0.0], [8, 0, 0], [0.55, 0.65, 0.18], "primary_dark", "jaw")
c("Mouth_Inner", J, [0, -0.3, 0.1], [8, 0, 0], [0.46, 0.55, 0.05], "mouth", "mouth")
c("Lower_Fang_L", J, [0.18, -0.55, 0.12], [8, 7, 0], [0.06, 0.05, 0.12], "teeth", "tooth", True)
c("Chin_Spike", J, [0, -0.1, -0.13], [30, 0, 0], [0.14, 0.2, 0.18], "secondary", "spine")

# ---- front legs (arm pivots)
c("Shoulder_L", A, [0.05, 0.0, 0.05], [0, -10, 0], [0.62, 0.72, 0.64], "primary_light", "shoulder", True)
c("UpperArm_L", A, [0.18, -0.05, -0.35], [-15, -8, 0], [0.5, 0.56, 0.52], "primary_base", "upper_arm", True)
c("Elbow_L", A, [0.2, 0.0, -0.6], [10, 0, 0], [0.5, 0.54, 0.22], "primary_dark", "arm_segment", True)
c("Forearm_L", A, [0.2, -0.06, -0.78], [12, 0, 0], [0.46, 0.52, 0.4], "primary_base", "forearm", True)
c("Foot_Front_L", A, [0.2, -0.18, -0.95], [0, 0, 0], [0.58, 0.66, 0.16], "primary_dark", "foot", True)
c("Elbow_Spike_L", A, [0.22, 0.27, -0.55], [-40, 0, 0], [0.1, 0.2, 0.18], "secondary", "spine", True)
for k, x in zip("ABC", (0.05, 0.2, 0.35)):
    c(f"Front_Claw_{k}_L", A, [x, -0.52, -0.97], [-15, 0, 0], [0.11, 0.16, 0.12], "accent_2", "claw", True)

# ---- hind legs
c("Thigh_L", L, [0.1, 0.0, -0.05], [15, 0, -5], [0.62, 0.82, 0.7], "primary_base", "thigh", True)
c("Knee_L", L, [0.12, -0.2, -0.4], [-20, 0, 0], [0.5, 0.48, 0.26], "primary_dark", "arm_segment", True)
c("Shin_L", L, [0.12, 0.05, -0.62], [25, 0, 0], [0.46, 0.5, 0.44], "primary_base", "shin", True)
c("Foot_L", L, [0.12, -0.12, -0.95], [0, 0, 0], [0.58, 0.74, 0.16], "primary_dark", "foot", True)
c("Heel_Spur_L", L, [0.12, 0.3, -0.9], [30, 0, 0], [0.1, 0.16, 0.14], "secondary", "claw", True)
for k, x in zip("ABC", (-0.03, 0.12, 0.27)):
    c(f"Hind_Claw_{k}_L", L, [x, -0.52, -0.97], [-15, 0, 0], [0.11, 0.16, 0.12], "accent_2", "claw", True)

# ---- tail: five tapering segments sweeping back and to the side, flame tip
for i, (pos, rot, dim, mat) in enumerate([([0, 0.2, -0.05], [-15, 0, 0], [0.72, 0.7, 0.62], "primary_base"),
                                          ([0.04, 0.62, -0.22], [-12, 0, 8], [0.58, 0.7, 0.5], "primary_base"),
                                          ([0.12, 1.02, -0.36], [-5, 0, 15], [0.46, 0.66, 0.4], "primary_dark"),
                                          ([0.24, 1.38, -0.42], [5, 0, 22], [0.36, 0.6, 0.32], "primary_base"),
                                          ([0.38, 1.7, -0.42], [10, 0, 30], [0.28, 0.55, 0.26], "primary_dark")]):
    c(f"Tail_Seg_{i + 1}", T, pos, rot, dim, mat, "tail")
c("Tail_Flame_1", T, [0.5, 1.92, -0.38], [30, 0, 35], [0.35, 0.3, 0.4], "secondary", "tail")
c("Tail_Flame_2", T, [0.56, 2.0, -0.18], [15, 10, 40], [0.25, 0.22, 0.35], "accent_1", "tail")
c("Tail_Flame_3", T, [0.46, 2.02, -0.52], [-20, 0, 25], [0.2, 0.2, 0.25], "accent_1", "tail")
for i, (x, y, z, s) in enumerate([(0.0, 0.25, 0.32, 0.3), (0.05, 0.65, 0.08, 0.26), (0.13, 1.03, -0.12, 0.22), (0.25, 1.38, -0.22, 0.18)]):
    c(f"Tail_Spike_{i + 1}", T, [x, y, z], [-30, 0, 8 + i * 6], [0.12, s * 0.8, s], "accent_1" if i % 2 == 0 else "secondary", "spine")

HEAD_SCALE = 1.5
for p in parts:
    if p["parent"] in (H, J):
        p["position"] = [round(v * HEAD_SCALE, 4) for v in p["position"]]
        p["dimensions"] = [round(v * HEAD_SCALE, 4) for v in p["dimensions"]]

bp = {
    "schema_version": 2,
    "id": "crimson_flame_drake",
    "name": "Crimson Flame Drake",
    "description": "A sturdy four-legged crimson cube drake with a long segmented neck, flame-coloured dorsal spikes, cream belly scales, curved horns, folded wings and a sweeping tail ending in a cube flame.",
    "style": "roblox_simulator_cube_monster",
    "geometry_mode": "cube_only",
    "cube_count_min": 45,
    "cube_count_target": 110,
    "cube_count_max": 115,
    "body_plan": "quadruped_dragon",
    "reference": "references/style_reference.png",
    "colors": {"primary_base": "#E8262B", "primary_light": "#FF5A3C", "primary_dark": "#A3121C", "secondary": "#FF8A1A",
               "accent_1": "#FFD23F", "accent_2": "#FFF1B8", "eye": "#FFF000", "mouth": "#2A0E12", "teeth": "#FFFFFF"},
    "pivots": [
        {"name": "Pivot_Body", "parent": "Monster_Root", "position": [0, 0, 1.2]},
        {"name": "Pivot_Head", "parent": "Pivot_Body", "position": [0, -1.95, 1.2]},
        {"name": "Pivot_Jaw", "parent": "Pivot_Head", "position": [0, -0.45, -0.38]},
        {"name": "Pivot_Arm_L", "parent": "Pivot_Body", "position": [0.88, -0.62, -0.3], "mirror_x": True},
        {"name": "Pivot_Leg_L", "parent": "Pivot_Body", "position": [0.72, 0.56, -0.2], "mirror_x": True},
        {"name": "Pivot_Wing_L", "parent": "Pivot_Body", "position": [0.62, -0.25, 0.72], "mirror_x": True},
        {"name": "Pivot_Tail", "parent": "Pivot_Body", "position": [0, 0.95, 0.05]},
    ],
    "parts": parts,
}
path = os.path.join(ROOT, "blueprints", "examples", "crimson_flame_drake.json")
with open(path, "w", encoding="utf-8") as f: json.dump(bp, f, indent=2)
print(path, "cubes after mirroring:", sum(2 if p.get("mirror_x") else 1 for p in parts))
