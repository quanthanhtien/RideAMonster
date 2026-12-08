"""Writes blueprints/examples/leaf_dragon.json - forest / leaf dragon from the user's reference sheet
(references/monster_reference/leaf_dragon, 24/11/2026). Body plan quadruped_dragon: front legs on the arm chain, long
horizontal body, long dragon head + lower jaw, brown branch antlers with leaves, lime leaf mane, long tail curling up
into a leaf tuft, yellow swirl plates, pink flowers, cream belly plates + claws + fangs, lime vine whiskers.
Units: head widths H (front view head = 45 px). Measured from the side (H 41 px, Y = 0 at the chest column) and front
panels; these are starting values for tools/fit_to_mesh_target.py (2D mode). This is the SEED; the fitted result is
written back to the same file by the fitter.
"""
import json
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def fp(pid, role, center, size, material, rot=(0, 0, 0), owner="head", mirror=False, adjacency=()):
    return {"id": pid, "role": role, "center": list(center), "size": list(size), "rot": list(rot), "material": material, "owner": owner,
            "mirror": mirror, "adjacency": list(adjacency)}


def acc(pid, role, host, at, size, material, rot=(0, 0, 0), mirror=False, sink=0.03):
    return {"id": pid, "role": role, "host": host, "at": list(at), "size": list(size), "rot": list(rot), "material": material, "mirror": mirror, "sink": sink}


FACE = [
    fp("Head_Cranium", "cranium", [0, 0, 0], [1.0, 1.1, 0.9], "base"),
    fp("Brow_L", "brow", [0.27, -0.5, 0.44], [0.5, 0.3, 0.2], "cyan", rot=[0, -10, 0], mirror=True, adjacency=["Head_Cranium"]),
    fp("Eye_Socket_L", "eye_socket", [0.3, -0.5, 0.23], [0.3, 0.16, 0.22], "shadow", mirror=True, adjacency=["Head_Cranium"]),
    fp("Eye_L", "eye", [0.3, -0.57, 0.23], [0.22, 0.06, 0.18], "eye", mirror=True, adjacency=["Eye_Socket_L"]),
    fp("Pupil_L", "pupil", [0.24, -0.595, 0.22], [0.07, 0.05, 0.13], "shadow", mirror=True, adjacency=["Eye_L"]),
    fp("Snout_Upper", "snout", [0, -0.95, -0.1], [0.7, 1.05, 0.4], "light", adjacency=["Head_Cranium"]),
    fp("Nose", "nose", [0, -1.52, 0.04], [0.52, 0.2, 0.26], "base", adjacency=["Snout_Upper"]),
    fp("Mouth_Backing", "mouth", [0, -0.8, -0.36], [0.64, 0.7, 0.16], "shadow", adjacency=["Head_Cranium"]),
    fp("Jaw_Lower", "jaw", [0, -0.82, -0.52], [0.72, 1.05, 0.22], "light", owner="jaw", adjacency=["Head_Cranium"]),
    fp("Fang_L", "fang", [0.25, -1.22, -0.36], [0.13, 0.11, 0.2], "teeth", owner="jaw", mirror=True, adjacency=["Jaw_Lower"]),
    fp("Cheek_L", "cheek", [0.6, -0.1, 0.32], [0.5, 0.26, 0.2], "cyan", rot=[0, -26, -18], mirror=True, adjacency=["Head_Cranium"]),
    fp("Cheek_Tip_L", "cheek", [0.9, -0.02, 0.48], [0.36, 0.2, 0.14], "cyan_tip", rot=[0, -34, -16], mirror=True, adjacency=["Cheek_L"]),
    fp("Crest", "crest", [0, -0.25, 0.62], [0.5, 0.55, 0.5], "cyan_tip", adjacency=["Head_Cranium"]),
]

ANTLERS = {   # tall brown branch antlers: trunk rises up / slightly back and out, side branches outward, top fork
    "root_node": "P0",
    "nodes": {"P0": [0.3, 0.15, 0.38], "P1": [0.62, 0.45, 0.85], "P2": [0.78, 0.7, 1.45], "P3": [0.86, 0.85, 1.85], "P4": [0.72, 1.0, 2.15],
              "B1": [1.12, 0.45, 1.15], "B2": [1.42, 0.5, 1.45], "B3": [1.25, 0.75, 1.65], "C1": [0.8, 1.3, 1.6], "T1": [1.1, 0.95, 2.1]},
    "edges": [["P0", "P1"], ["P1", "P2"], ["P2", "P3"], ["P3", "P4"], ["P1", "B1"], ["B1", "B2"], ["P2", "B3"], ["P2", "C1"], ["P3", "T1"]],
    "widths": [0.28, 0.25, 0.22, 0.18, 0.18, 0.15, 0.16, 0.16, 0.15],
    "materials": ["brown"] * 9,
    "overlap": 0.04,
    "proxy_edge": ["P0", "P3"],
}

LEAF = "cyan"; LEAF_L = "cyan_tip"; LEAF_D = "cyan_shadow"
LEAF_TONES = [LEAF, LEAF_L, "highlight", LEAF_D]


def leaves(prefix, host, spots, size=(0.42, 0.3, 0.38), mirror=True):
    """Small chunky leaves (0.3-0.45 H) at `spots` (host half-extent coords), alternating tone and tilt - the reference's
    foliage is MANY small leaves, never a few big slabs."""
    out = []
    for i, at in enumerate(spots):
        rot = [(-1) ** i * 25, (-1) ** (i // 2) * 20, (i * 37) % 60 - 30]
        out.append(acc(f"Leaf_{prefix}{i + 1}{'_L' if mirror else ''}", "leaf", host, at, size, LEAF_TONES[i % 4], rot=rot, mirror=mirror, sink=0.06))
    return out


ACCENTS = [
    # claws (cream) on front paws and hind feet
    acc("Claw_A_L", "claw", "Fist_L", [-0.6, -1.0, -0.5], [0.2, 0.26, 0.24], "teeth", mirror=True),
    acc("Claw_B_L", "claw", "Fist_L", [0.0, -1.0, -0.5], [0.2, 0.26, 0.24], "teeth", mirror=True),
    acc("Claw_C_L", "claw", "Fist_L", [0.6, -1.0, -0.5], [0.2, 0.26, 0.24], "teeth", mirror=True),
    acc("Toe_A_L", "toe_claw", "Foot_L", [-0.55, -1.0, -0.4], [0.2, 0.24, 0.22], "teeth", mirror=True),
    acc("Toe_B_L", "toe_claw", "Foot_L", [0.0, -1.0, -0.4], [0.2, 0.24, 0.22], "teeth", mirror=True),
    acc("Toe_C_L", "toe_claw", "Foot_L", [0.55, -1.0, -0.4], [0.2, 0.24, 0.22], "teeth", mirror=True),
    # cream belly plates
    acc("Belly_Chest", "chest_plate", "Chest", [0.0, -1.0, -0.1], [1.0, 0.16, 1.1], "teeth"),
    acc("Belly_Mid", "chest_plate", "Abdomen", [0.0, -1.0, 0.0], [1.0, 0.16, 1.2], "teeth"),
    # yellow swirls (PAINTED on the body: no geometry)
    acc("Swirl_Shoulder_L", "swirl", "Shoulder_L", [1.0, 0.0, 0.0], [0.16, 0.6, 0.6], "yellow", mirror=True),
    acc("Swirl_Hip_L", "swirl", "Thigh_L", [1.0, 0.0, 0.3], [0.16, 0.55, 0.55], "yellow", mirror=True),
    acc("Swirl_Side_L", "swirl", "Chest", [1.0, 0.2, 0.0], [0.16, 0.55, 0.55], "yellow"),
    acc("Swirl_Side_R", "swirl", "Chest", [-1.0, 0.2, 0.0], [0.16, 0.55, 0.55], "yellow"),
    acc("Swirl_Body_L", "swirl", "Abdomen", [1.0, 0.0, -0.2], [0.16, 0.55, 0.55], "yellow"),
    acc("Swirl_Body_R", "swirl", "Abdomen", [-1.0, 0.0, -0.2], [0.16, 0.55, 0.55], "yellow"),
    acc("Swirl_Tail_L", "swirl", "Tail_1", [1.0, 0.0, 0.0], [0.14, 0.45, 0.45], "yellow"),
    acc("Swirl_Tail_R", "swirl", "Tail_1", [-1.0, 0.0, 0.0], [0.14, 0.45, 0.45], "yellow"),
    # foliage: many small leaves along the back, neck, head, tail and antlers
    *leaves("Neck", "Neck", [[0.6, 1.0, 0.6]]),
    *leaves("Back", "Chest", [[0.55, 1.0, 0.5], [0.8, 0.7, -0.2]]),
    *leaves("Mid", "Abdomen", [[0.5, 1.0, 0.4], [0.85, 0.7, -0.3]]),
    *leaves("Hip", "Pelvis", [[0.6, 1.0, 0.4]]),
    *leaves("Tail", "Tail_2", [[0.7, 1.0, 0.0]], size=(0.36, 0.26, 0.34)),
    *leaves("Tuft", "Tail_Tip", [[0.6, 0.3, 1.0], [0.7, -0.6, 0.4]], size=(0.45, 0.32, 0.42)),
    *leaves("Cheek", "Cheek_Tip_L", [[1.0, 0.0, 0.3]], size=(0.4, 0.2, 0.36)),
    *leaves("Antler", "Antler_B1B2_L", [[0.0, 0.0, 1.0]], size=(0.42, 0.16, 0.5)),
    *leaves("AntlerTop", "Antler_P3T1_L", [[0.0, 0.0, 1.0]], size=(0.4, 0.16, 0.48)),
    *leaves("AntlerMid", "Antler_P2B3_L", [[0.0, 0.0, 0.8]], size=(0.38, 0.16, 0.45)),
    # flowers + whiskers
    acc("Flower_Back", "flower", "Chest", [0.6, 0.9, 0.7], [0.2, 0.2, 0.2], "pink"),
    acc("Flower_Body_R", "flower", "Abdomen", [-0.9, 0.3, 0.5], [0.2, 0.2, 0.2], "pink"),
    acc("Flower_Tail", "flower", "Tail_Tip", [0.8, -0.6, 0.0], [0.2, 0.2, 0.2], "pink"),
    acc("Whisker_1_L", "whisker", "Cheek_L", [1.0, -0.6, -1.0], [0.9, 0.12, 0.12], LEAF, rot=[0, 65, -35], mirror=True, sink=0.0),
    acc("Whisker_2_L", "whisker", "Whisker_1_L", [1.0, 0.0, 0.0], [0.12, 0.12, 0.9], LEAF, rot=[0, 0, 0], mirror=True, sink=0.0),
]

bp = {
    "id": "leaf_dragon",
    "name": "Leaf Dragon",
    "version": "6.0",
    "geometry_mode": "strict_cube",
    "unit": "head_width",
    "H_m": 0.19,
    "body_plan": "quadruped_dragon",
    "seed": 7,
    "description": "Forest leaf dragon: long green body on four short legs, long dragon head with lower jaw and cream fangs, yellow eyes, brown branch antlers with leaves, lime leaf mane, tail curling up into a leaf tuft with flowers, yellow swirl plates, cream belly plates and claws, lime vine whiskers.",
    "landmarks": {
        "pelvis": [0, 2.2, 1.5], "chest": [0, 0.0, 1.8], "neck": [0, -0.5, 2.65], "head": [0, -1.1, 3.0], "jaw": [0, -1.4, 2.58],
        "shoulder_L": [1.04, 0.2, 1.8], "elbow_L": [1.25, 0.15, 0.9], "wrist_L": [1.35, -0.3, 0.3], "hip_L": [0.85, 2.2, 1.2],
        "knee_L": [0.9, 2.0, 0.7], "ankle_L": [0.9, 2.3, 0.3], "tail_base": [0, 3.05, 1.3], "tail_tip": [0, 3.7, 3.3]},
    "modules": {"blockout": "brawler_v6", "face": "brute_face_v6", "antlers": "wide_branch_v6", "limbs": "heavy_forearm_v6", "tail": "short_segmented_v6"},
    "params": {
        "blockout": {
            "pelvis": {"size": [1.8, 1.4, 1.2], "material": "base"},
            "abdomen": {"width": 1.8, "depth": 1.5, "overlap": 0.4, "from": 0.0, "material": "base"},
            "chest": {"size": [1.9, 1.5, 1.5], "material": "base"},
            "shoulder": {"size": [1.0, 1.0, 1.0], "rot": [0, -8, 0], "material": "light"},
            "upper_arm": {"width": 0.85, "depth": 0.9, "overlap": 0.3, "material": "base"},
            "forearm": {"width": 0.8, "depth": 0.85, "overlap": 0.2},
            "fist": {"size": [1.0, 1.1, 0.42], "offset": [0, -0.15, -0.12], "rot": [0, 0, 0], "material": "shadow"},
            "thigh": {"width": 0.95, "depth": 1.0, "overlap": 0.3, "material": "base"},
            "shin": {"width": 0.8, "depth": 0.8, "overlap": 0.1, "material": "shadow"},
            "foot": {"size": [1.0, 1.15, 0.38], "offset": [0, -0.2, -0.2], "material": "shadow"},
            "antler_proxy": {"width": 0.26, "material": "brown"},
        },
        "face": {"head_pitch_deg": 0.0, "parts": FACE},
        "antlers": ANTLERS,
        "limbs": {"forearm_split": 0.5, "forearm_overlap": 0.2,
                  "forearm_a": {"width": 0.8, "depth": 0.85, "material": "base"}, "forearm_b": {"width": 0.85, "depth": 0.9, "material": "light"},
                  "neck": {"width": 0.95, "depth": 0.95, "from": 0.2, "to": 0.6, "overlap": 0.15, "material": "base"},
                  "accents": ACCENTS},
        "tail": {"points": [[0, 3.6, 0.95], [0, 4.15, 1.45], [0, 4.1, 2.4]],
                 "segments": [{"width": 0.9, "depth": 0.95, "material": "base"}, {"width": 0.75, "depth": 0.8, "material": "shadow"},
                              {"width": 0.62, "depth": 0.66, "material": "base"}, {"width": 0.52, "depth": 0.55, "material": "light"}],
                 "tip": {"length": 0.35, "width": 0.45, "depth": 0.45, "material": "light"}},
    },
    "palette": {"shadow": "#153412", "base": "#215924", "light": "#367A2F", "highlight": "#5A9C2C",
                "cyan_shadow": "#83BF30", "cyan": "#AFE041", "cyan_tip": "#D9F064",
                "yellow": "#F9D03A", "eye": "#F9D03A", "teeth": "#E7D191", "mouth": "#153412", "brown": "#8B5C22", "pink": "#EFA2B3"},
    "palette_source": "k-means clusters of the reference (main dark-green ramp, lime leaf ramp) + direct samples (antler brown, flower pink, belly cream, swirl gold); tools/extract_palette.py could not split continuous green hues (limitation logged)",
    "palette_shares_ref": {"main": 0.654, "accent": 0.173, "feature": 0.173},  # pixel classes: gold 8 %, cream 4.4 %, brown 4.9 %, pink 0.2 %, lime 17.3 %
    "emission": {"eye": 0.18},
    "budget": {"min": 45, "target": 90, "max": 115},
    "rig": {"type": "armature_rigid", "export_name": "LeafDragon"},
    "reference_manifest": {
        "character_reference": ["references/monster_reference/leaf_dragon/character_sheet.png"],
        "calibration": "references/monster_reference/leaf_dragon/calibration.json",
        "style_reference": ["references/approved_monsters/purple_antler_brute/tripo_edit_v05/tripo_vs_edited.png"],
        "map_reference": [], "rejected_reference": []},
    "proportion_ranges": {
        "_source": "measured on the leaf_dragon reference panels (front head = 45 px = 1 H; side scaled to the same height); +-12 %; height_no_antler upper bound 4.4 because the side-panel scale (41 px per H) is an assumption - the tail tuft measures 3.9-4.3 H depending on it",
        "head_height": [0.9, 1.7], "chest_width": [1.6, 2.4], "waist_width": [1.4, 2.3], "arm_span": [3.5, 4.8], "antler_span": [1.8, 3.4],
        "height_no_antler": [3.0, 4.4], "height_with_antler": [4.3, 5.6], "upper_arm_width": [0.6, 1.2], "forearm_width": [0.6, 1.2],
        "visible_legs": [0.5, 1.3], "torso_lean_deg": [65, 98]},
}
path = os.path.join(ROOT, "blueprints", "examples", "leaf_dragon.json")
with open(path, "w", encoding="utf-8") as f: json.dump(bp, f, indent=2)
print(path)
