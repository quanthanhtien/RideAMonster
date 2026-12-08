"""Writes blueprints/examples/purple_antler_brute_blocks_seed.json (the UNFITTED seed; purple_antler_brute_blocks.json is the fitted result) (cube-block rebuild of the Tripo sample model
Assets/_Game/Models/tripo_convert_16326527-...fbx, fitted to its EXACT orthographic silhouettes; H = 0.19 m).
Based on purple_antler_brute_v6 (spec 6.0 seed: landmarks + modules + palette +
reference manifest). Numbers are in head widths (H = cranium width); H_m converts to metres.

`landmarks_spec_seed` keeps the unfitted seed from spec 6.0 section 04 for traceability. `landmarks` is the
same skeleton FITTED to the user's character sheet (references/monster_reference/purple_antler_brute,
front + side panels, see calibration.json): the sheet shows a much wider, more hunched brute than the seed
(arm span ~4.8 H instead of 2.8-3.3 H). Seeds are starting values; this file is NOT an approved baseline.
"""
import json
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def face_part(pid, role, center, size, material, rot=(0, 0, 0), owner="head", mirror=False, adjacency=(), stage=None):
    p = {"id": pid, "role": role, "center": list(center), "size": list(size), "rot": list(rot), "material": material, "owner": owner,
         "mirror": mirror, "adjacency": list(adjacency)}
    if stage: p["stage"] = stage
    return p


def acc(pid, role, host, at, size, material, rot=(0, 0, 0), mirror=False, sink=0.03):
    return {"id": pid, "role": role, "host": host, "at": list(at), "size": list(size), "rot": list(rot), "material": material, "mirror": mirror, "sink": sink}


FACE = [
    face_part("Head_Cranium", "cranium", [0, 0.1, 0], [1.0, 1.25, 1.0], "base"),
    # double angry brow: outer end higher (rot about Y < 0 on the left side), heavy and dark
    face_part("Brow_L", "brow", [0.25, -0.46, 0.22], [0.51, 0.23, 0.18], "shadow", rot=[0, -10, 0], mirror=True, adjacency=["Head_Cranium"]),
    face_part("Eye_Socket_L", "eye_socket", [0.28, -0.46, 0.06], [0.33, 0.17, 0.22], "shadow", mirror=True, adjacency=["Head_Cranium"]),
    face_part("Eye_L", "eye", [0.28, -0.55, 0.06], [0.24, 0.06, 0.18], "eye", mirror=True, adjacency=["Eye_Socket_L"]),
    face_part("Pupil_L", "pupil", [0.21, -0.585, 0.05], [0.07, 0.03, 0.13], "mouth", mirror=True, adjacency=["Eye_L"]),
    face_part("Snout_Upper", "snout", [0, -0.49, -0.13], [0.58, 0.40, 0.28], "light", adjacency=["Head_Cranium"]),
    face_part("Nose", "nose", [0, -0.69, -0.06], [0.43, 0.16, 0.19], "shadow", adjacency=["Snout_Upper"]),
    face_part("Mouth_Backing", "mouth", [0, -0.45, -0.35], [0.56, 0.14, 0.24], "mouth", adjacency=["Head_Cranium"]),
    face_part("Jaw_Lower", "jaw", [0, -0.47, -0.5], [0.68, 0.56, 0.2], "light", owner="jaw", adjacency=["Head_Cranium"]),
    face_part("Fang_L", "fang", [0.22, -0.65, -0.38], [0.12, 0.12, 0.17], "teeth", owner="jaw", mirror=True, adjacency=["Jaw_Lower"]),
    # flared cheek / ear spikes (yaw 15-30 deg out, outer end raised), two layers per side
    face_part("Cheek_L", "cheek", [0.66, 0.0, 0.3], [0.66, 0.34, 0.24], "light", rot=[0, -30, -14], mirror=True, adjacency=["Head_Cranium"]),
    face_part("Cheek_Tip_L", "cheek", [0.95, 0.06, 0.56], [0.38, 0.22, 0.16], "highlight", rot=[0, -36, -14], mirror=True, adjacency=["Cheek_L"]),
    # tall cyan crest rising from the forehead between the antlers
    face_part("Crest", "crest", [0, -0.12, 0.8], [0.44, 0.4, 0.8], "cyan", adjacency=["Head_Cranium"]),
]

ANTLERS = {
    "root_node": "P0",
    "nodes": {"P0": [0.33, 0.3, 0.40], "P1": [0.95, 0.4, 0.75], "P2": [1.45, 0.45, 1.05], "P3": [1.95, 0.5, 1.4],
              "P4": [2.0, 0.55, 2.05], "B1": [1.25, 0.4, 1.5], "B2": [1.2, 0.4, 2.0], "C1": [1.7, 0.45, 1.85]},
    "edges": [["P0", "P1"], ["P1", "P2"], ["P2", "P3"], ["P3", "P4"], ["P2", "B1"], ["B1", "B2"], ["P3", "C1"]],
    "widths": [0.5, 0.46, 0.4, 0.34, 0.34, 0.3, 0.28],
    "materials": ["cyan_shadow", "cyan", "cyan", "cyan_tip", "cyan", "cyan_tip", "cyan_tip"],
    "overlap": 0.04,
    "proxy_edge": ["P0", "P3"],
}

ACCENTS = [
    # cyan claws on the fist front-bottom (2-3 short ones), thumb claw
    acc("Claw_A_L", "claw", "Fist_L", [-0.6, -1.0, -0.55], [0.2, 0.26, 0.22], "cyan", mirror=True),
    acc("Claw_B_L", "claw", "Fist_L", [0.0, -1.0, -0.55], [0.2, 0.26, 0.22], "cyan", mirror=True),
    acc("Claw_C_L", "claw", "Fist_L", [0.6, -1.0, -0.55], [0.2, 0.26, 0.22], "cyan", mirror=True),
    # yellow armour studs: shoulder top-outer, elbow outer, forearm outer
    acc("Stud_Shoulder_L", "stud", "Shoulder_L", [0.55, -0.2, 1.0], [0.26, 0.26, 0.12], "yellow", rot=[0, 0, 45], mirror=True),
    acc("Stud_Elbow_L", "stud", "Forearm_A_L", [1.0, 0.0, 0.2], [0.1, 0.24, 0.24], "yellow", rot=[45, 0, 0], mirror=True),
    acc("Stud_Forearm_L", "stud", "Forearm_B_L", [1.0, -0.3, -0.3], [0.1, 0.26, 0.26], "yellow", rot=[45, 0, 0], mirror=True),
    # two toe claws per foot
    acc("Toe_A_L", "toe_claw", "Foot_L", [-0.5, -1.0, -0.3], [0.2, 0.22, 0.18], "cyan", mirror=True),
    acc("Toe_B_L", "toe_claw", "Foot_L", [0.5, -1.0, -0.3], [0.2, 0.22, 0.18], "cyan", mirror=True),
    # cyan chest plates beside the neck + a light belly plate
    acc("Chest_Plate_L", "chest_plate", "Chest", [0.55, -1.0, 0.45], [0.42, 0.14, 0.5], "cyan_shadow", mirror=False),
    acc("Chest_Plate_R", "chest_plate", "Chest", [-0.55, -1.0, 0.45], [0.42, 0.14, 0.5], "cyan_shadow", mirror=False),
    acc("Belly_Plate", "chest_plate", "Abdomen", [0.0, -1.0, 0.1], [0.62, 0.12, 0.5], "light"),
    # dorsal spines along the spine line: neck -> chest -> abdomen -> pelvis -> tail
    acc("Spine_1", "spine", "Neck", [0, 1.0, 0.3], [0.5, 0.7, 0.7], "cyan", rot=[-20, 0, 0], sink=0.05),
    acc("Spine_2", "spine", "Chest", [0, 1.0, 0.4], [0.66, 0.9, 0.8], "cyan_tip", rot=[-15, 0, 0], sink=0.0),
    acc("Spine_3", "spine", "Chest", [0, 1.0, -0.45], [0.62, 0.9, 0.75], "cyan", rot=[-15, 0, 0], sink=-0.16),
    acc("Spine_4", "spine", "Abdomen", [0, 1.0, -0.35], [0.56, 0.85, 0.66], "cyan_tip", rot=[-15, 0, 0], sink=-0.15),
    acc("Spine_5", "spine", "Pelvis", [0, 0.6, 1.0], [0.5, 0.7, 0.7], "cyan", rot=[-35, 0, 0], sink=-0.12),
    acc("Spine_6", "spine", "Tail_1", [0, 1.0, 0.1], [0.42, 0.55, 0.5], "cyan_tip", rot=[-10, 0, 0], sink=0.0),
]

bp = {
    "id": "purple_antler_brute_blocks",
    "name": "Purple Antler Brute Blocks",
    "version": "6.0",
    "geometry_mode": "strict_cube",
    "unit": "head_width",
    "H_m": 0.177,
    "body_plan": "hunched_brawler",
    "seed": 42,
    "description": "Hunched purple cube brute: small angry head low between huge shoulders, double brow, yellow eyes, short fangs on the lower jaw, flared cheek spikes, tall cyan crest, wide branching cyan antlers, massive forearms with yellow studs and cyan claws, short legs, cyan dorsal spines, short tail.",
    "landmarks_spec_seed": {
        "pelvis": [0, 0.2, 0.86], "chest": [0, 0, 1.52], "neck": [0, -0.3, 1.77], "head": [0, -0.55, 1.94], "jaw": [0, -0.67, 1.62],
        "shoulder_L": [0.73, 0, 1.68], "elbow_L": [0.94, 0.1, 1.1], "wrist_L": [1.16, -0.37, 0.38], "hip_L": [0.43, 0.2, 0.86],
        "knee_L": [0.49, -0.04, 0.48], "ankle_L": [0.53, 0.2, 0.15], "tail_base": [0, 0.63, 0.89], "tail_tip": [0, 1.16, 0.75]},
    "landmarks": {
        "pelvis": [0, 0.63, 1.47], "chest": [0, 0.0, 2.0], "neck": [0, -0.63, 2.6], "head": [0, -1.53, 2.6], "jaw": [0, -1.3, 2.2],
        "shoulder_L": [1.58, -0.63, 2.2], "elbow_L": [2.0, -0.95, 1.32], "wrist_L": [2.0, -1.58, 0.55], "hip_L": [0.84, 0.79, 1.16],
        "knee_L": [0.84, 0.42, 0.63], "ankle_L": [0.84, 0.74, 0.21], "tail_base": [0, 1.3, 1.15], "tail_tip": [0, 2.5, 0.65]},
    "modules": {"blockout": "brawler_v6", "face": "brute_face_v6", "antlers": "wide_branch_v6", "limbs": "heavy_forearm_v6", "tail": "short_segmented_v6"},
    "params": {
        "blockout": {
            "pelvis": {"size": [2.1, 1.5, 0.8]},
            "abdomen": {"width": 2.0, "depth": 1.5, "overlap": 0.4, "from": 0.1},
            "chest": {"size": [2.2, 1.6, 1.4]},
            "shoulder": {"size": [1.3, 1.3, 1.3], "offset": [0, 0, 0.0], "rot": [0, -12, 0]},
            "upper_arm": {"width": 1.15, "depth": 1.15, "overlap": 0.4},
            "forearm": {"width": 1.05, "depth": 1.0, "overlap": 0.2},
            "fist": {"size": [1.45, 1.3, 0.8], "offset": [0, -0.05, -0.15], "rot": [-8, 0, 0]},
            "thigh": {"width": 0.9, "depth": 0.9, "overlap": 0.3},
            "shin": {"width": 0.85, "depth": 0.8, "overlap": 0.1},
            "foot": {"size": [1.0, 1.2, 0.36], "offset": [0, -0.2, -0.05]},
            "antler_proxy": {"width": 0.26},
        },
        "face": {"head_pitch_deg": 0.0, "parts": FACE},
        "antlers": ANTLERS,
        "limbs": {"forearm_split": 0.5, "forearm_overlap": 0.22,
                  "forearm_a": {"width": 1.3, "depth": 1.3, "material": "base"}, "forearm_b": {"width": 1.5, "depth": 1.45, "material": "light"},
                  "neck": {"width": 0.75, "depth": 0.7, "from": 0.3, "to": 0.55, "overlap": 0.1, "material": "shadow"},
                  "accents": ACCENTS},
        "tail": {"mid_t": 0.5, "mid_offset": [0, 0, 0.12],
                 "segments": [{"width": 0.9, "depth": 0.9, "material": "base"}, {"width": 0.75, "depth": 0.75, "material": "shadow"}],
                 "tip": {"length": 0.22, "width": 0.3, "depth": 0.32, "material": "highlight"}},
    },
    "palette": {"shadow": "#411699", "base": "#6926CE", "light": "#9245EB", "highlight": "#B85AF3", "cyan": "#27BCEB",
                "cyan_shadow": "#168CCB", "cyan_tip": "#82E6FA", "yellow": "#FFDA26", "eye": "#FFDA26", "mouth": "#21102F", "teeth": "#FFF8E8"},
    "emission": {"eye": 0.18},
    "budget": {"min": 45, "target": 70, "max": 115},
    "reference_manifest": {
        "character_reference": ["references/monster_reference/purple_antler_brute/character_sheet.png"],
        "calibration": "references/monster_reference/purple_antler_brute/calibration.json",
        "style_reference": ["references/monster_reference/purple_antler_brute/character_sheet.png"],
        "map_reference": [],
        "rejected_reference": ["references/rejected/purple_antler_brute_v5_contact_sheet.png"],
        "mesh_target": "references/monster_reference/purple_antler_brute/mesh_target/tripo_sample.npz",
        "sample_model": "../../Assets/_Game/Models/tripo_convert_16326527-3c49-4796-96c9-579513b16649.fbx",
    },
    "proportion_ranges": {
        "_source": "measured on the 3D sample's exact silhouettes (H = 0.19 m); loose because the sample has no part segmentation - silhouette IoU against the sample is the primary gate",
        "head_height": [0.95, 1.4], "chest_width": [1.3, 2.1], "waist_width": [1.0, 2.2], "arm_span": [4.8, 5.8], "antler_span": [4.0, 4.9],
        "height_no_antler": [3.1, 3.8], "height_with_antler": [4.4, 5.3], "upper_arm_width": [0.6, 1.3], "forearm_width": [1.0, 1.7],
        "visible_legs": [0.4, 1.2], "torso_lean_deg": [30, 75],
    },
}
path = os.path.join(ROOT, "blueprints", "examples", "purple_antler_brute_blocks_seed.json")   # SEED only: the fitted, hand-fixed source of truth is purple_antler_brute_blocks.json (fit_to_mesh_target + manual fixes); never overwrite it from here
with open(path, "w", encoding="utf-8") as f: json.dump(bp, f, indent=2)
print(path)
