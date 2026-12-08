---
name: cube-monster-design
description: Create a new game monster from a reference image ONLY, in the locked "chunky_lowpoly_block_v1" style (approved golden PurpleAntlerBrute_TripoEdit) - reference analysis, block blueprint, automatic rule-aware fit, low-poly mesh style pass, palette/tone colouring, 19-bone rig, style + QA checks. Use whenever asked to make, revise or export a monster model.
---

# Monster from a reference image – locked style "chunky_lowpoly_block_v1"

**Style golden (approved 24/11/2026):** `references/approved_monsters/purple_antler_brute/tripo_edit_v05/`
(in Unity: `Assets/_Game/Models/PurpleAntlerBrute_TripoEdit/`). It DEFINES the look; it is never edited or traced for
new monsters. Every new monster is generated from its own reference image and must pass the style lock
`config/style_lock/style_lock.json`. Lessons and history: `docs/NOTES_model_mau_tripo.md`.

## What the locked style is (measured from the golden with `tools/measure_style.py`)

| Aspect | Rule (golden value) |
|---|---|
| Mesh | one low-poly body made of chunky segments, one segment per bone, segments overlap at the joints; small crisp boxes for eyes, pupils, fangs, studs, claws, toe claws |
| Facets | ~1.1k triangles (900–1500; golden 1162), median face 0.05–0.16 H² (0.09), box edges 38–62 % (50 %), chamfered corners 18–38 % (27 %), coplanar 10–35 % |
| Shading | flat (no smooth shading, no normal map, no texture noise) |
| Colour | ONE flat palette colour per face; main ramp 4 tones (shadow/base/light/highlight, area shares 31/30/22/17 %), accent ramp 3 tones (cyan_shadow/cyan/cyan_tip, 37/28/35 %), yellow studs + eyes, white teeth, dark mouth; ≤ 11 colours. Tones are scattered per facet (not a lighting gradient) |
| Golden mix | main 66 %, accent 32 %, yellow 1.9 %, white 0.1 % of the surface |
| Rig | 19 bones: Pelvis, Spine, Chest, Neck, Head, Jaw, Shoulder/Elbow/Wrist L+R, Hip/Knee/Ankle L+R, Tail; every segment 100 % on its bone; Unity Rig = Generic |
| Body plan prior (hunched_brawler) | width/height 0.98–1.20 (1.09), depth/height 0.94–1.15 (1.04): long horizontal back with a cyan mane, thin U-shaped antler tines, head low between the shoulders, fists on the ground, short legs, tail behind |
| Scale | golden is 0.915 m tall; set `H_m` so a new monster's height fits its game role |

## Workflow (one command once steps 1–2 are done) – APPROVED by the user 24/11/2026 (`config/style_lock/pipeline_approval.json`)

```
python -I -X utf8 tools/make_monster_from_ref.py <blueprint.json> <out_dir> <ExportName> --palette
```
= extract palette → rule-aware 2D fit → QA → style pass (Blender headless) → style check. Result: CANDIDATE awaiting the
user's approval (`make_report.json`, FBX, .blend, renders, rig). The steps in detail:

### 1. Analyse the reference image (blocks need proportions, colours need the palette)
1. Put the sheet in `references/monster_reference/<id>/`; write `calibration.json` with one panel per view (`crop` in sheet
   pixels, `flip_x` so the side faces image-right, `model_view`: front / side / three_quarter_ref, `confidence`).
2. Background removal on the LOCAL ComfyUI (BiRefNet_toonout; start the server, stop it afterwards):
   `python -I -X utf8 tools/comfy_rmbg.py <panel.png> <rmbg_<view>.png>` → `mask_file` per panel →
   `python -I -X utf8 tools/extract_reference_masks.py <dir>`. Check every `*_mask_check.png`.
3. A perspective hero panel gets ONE fitted orthographic camera (`camera_fit.three_quarter_ref`), frozen.
4. `python -I -X utf8 tools/reference_proportion_map.py <dir>` → bbox, W/H, width profile, horn spread, head / shoulder bands,
   leg gap (in head widths H). Write the body's `proportion_ranges` (±10 %) into the blueprint with their source.
5. Palette: `python -I -X utf8 tools/extract_palette.py <dir> --write <blueprint.json>` – k-means over character pixels,
   families by hue gaps, ramps = luminance bands at the locked tone shares (brute: within ~5/255 of the golden palette).
   Illustrated side panels are often drawn compact: trust front / three-quarter more and rely on the body-plan prior.

### 2. Block blueprint (V6, the structure the mesh is made from)
Copy the nearest example (`blueprints/examples/purple_antler_brute_refonly.json`) and edit; units = head widths H.
- **Landmarks** (left side, mirrored): pelvis, chest, neck, head, jaw (= jaw HINGE, head-local ≈ (0, −0.21, −0.40)), shoulder,
  elbow, wrist, hip, knee, ankle, tail_base, tail_tip. +X = monster's left, −Y = forward, +Z up.
- **Primary masses** (`params.blockout`): pelvis, abdomen, chest, shoulder, upper arm, forearm (2 growing blocks), fist,
  thigh, shin, foot – segments run joint → joint.
- **Face** (`params.face.parts`, head-local): cranium, 2 angled brows (outer end up 8–12°), eye sockets, eyes, pupils (sunk
  into the eyes), stepped snout + protruding nose, dark mouth backing (visible gap), lower jaw on Pivot_Jaw with 2–4 short
  fangs, 2 flared cheek spikes per side, crest.
- **Horns / antlers** (`params.antlers`): node graph, main beam spreads sideways first (first segment ≥ 40° from vertical),
  ≥ 2 tips per side, root dark → cyan → light tips.
- **Accents** (`params.limbs.accents`): every accent has a `host` + `at` (never floating): claws, studs, toe claws, chest
  plates, dorsal spines along the spine line.
- **Rig / gait**: `"rig": {"type": "armature_rigid"}`; knuckle-walkers declare `smoke_pose_overrides` (body lift for Walk / Run /
  Roar) – a gait choice, never a looser threshold.

### 3. Fit the blocks to the reference silhouettes (automatic)
`python -I -X utf8 tools/fit_to_mesh_target.py <blueprint.json> --sweeps 8 --res 192`
Bounded coordinate descent (one parameter per step) maximising mean IoU front / side / three-quarter against the reference
masks; a step is kept only if it does NOT add a rule violation (proportion ranges, anatomy rules, antler rules, landmark
order, feet on the ground) and it is pulled into the style-lock body-plan prior. The cranium and the jaw hinge are not
fitted (the jaw hinge follows the head). Then `qa_v6.evaluate` must have no hard failures (fix by hand what the fitter
cannot: pupils sinking into eyes, gait overrides). Brute: 0.78 → 0.87 / 0.84 / 0.82 with 0 violations.

### 4. Mesh style pass (blocks → locked low-poly look)
`blender --background --factory-startup --python tools/stylize_from_blueprint.py -- <bp.json> <out> <Name> 0.055 1150`
- each bone's blocks are unioned on their own (voxel 0.055 H) → collapse-decimate to the triangle budget (area-weighted per
  segment) → planar dissolve 4° (box faces become clean quads, corners keep chamfers). A GLOBAL union melts antler tines
  and fuses arms into the body – never use one.
- feature blocks (eyes, pupils, fangs, studs, claws, toe claws) are added as crisp boxes.

### 5. Colour (one flat colour per face)
- family = material of the nearest block (main ramp / accent ramp / eye / yellow / teeth / mouth);
- tone = 0.2 × facing the light (top-front-left) + 0.9 × per-facet scatter + the block's tone bias (shadow −0.45, base −0.1,
  light +0.2, highlight +0.4; cyan_shadow −0.4, cyan_tip +0.4), cut at the locked tone shares BY AREA;
- a strong light gradient makes the model pastel / pink on the camera side – keep the scatter dominant.

### 6. Rig
19 bones from the pivots (`generator/rig_builder.build_armature`), each segment 100 % on its bone (no stretching; segments
overlap at joints). FBX: armature + one mesh, `-Y` forward, `Z` up, scale 1, `bake_space_transform` false, no leaf bones.

### 7. Checks before showing the user
- `tools/measure_style.py` + `python -I -X utf8 validation/style_validator.py <measured.json> <body_plan>` → PASS
- re-import: 1 armature, 1 mesh, 19 bones, 0 unweighted vertices; 6 smoke poses (Idle, Walk, Run, Jump, Attack, Roar): no
  detaching, no deep ground penetration
- black-on-white silhouette compare + `mismatch_report.md` against the reference views
- side-by-side renders with the golden (three_quarter, gameplay, front, side)
- report honestly: per-view IoU, style items, what differs; never claim approval – the user approves.

## Known limits (24/11/2026)
- A reference sheet that is an illustration gives an approximate side view; the body-plan prior corrects the extents, not the
  full profile (brute from the image only vs golden, 3D IoU: front 0.82, side 0.67, top 0.72).
- Antlers fitted to a thick drawn silhouette come out thicker than the golden's thin tines.
- New body plans (quadruped, serpent, flyer) need their own blueprint example and their own body-plan prior after the first
  approved model of that plan.
- Unity import still has to be verified in Unity (Generic rig, texture/material import).

## Legacy
The cube-only V5 flow (`main.run`, blueprint v2, `main.approve`) and the V6 cube pipeline (`main.run_v6`) still exist and are
documented in `README.md`; they produce the block stage only, not the locked final look.
