# Cube Monster Generator (spec v6.0 – Anatomy-driven procedural modeling)

Blueprint-driven, cube-only Roblox-style monsters built in Blender (through the Blender MCP) and exported for Unity.

**The AI decides what the monster looks like → the blueprint defines its exact structure → the generator builds it → validators enforce the rules.**

Agent guide: `skills/cube-monster-design/SKILL.md` · agent notes: `CLAUDE.md` · brief template: `templates/monster_prompt_template.md` · spec: `docs/Cube_Monster_Generator_V6.docx`.

## LOCKED STYLE (24/11/2026) – read this first

New monsters are made from a reference image only, in the style locked from the approved `PurpleAntlerBrute_TripoEdit`:
`config/style_lock/style_lock.json`. Full guide: `skills/cube-monster-design/SKILL.md`. One command after the reference is calibrated:

```
python -I -X utf8 tools/make_monster_from_ref.py <blueprint.json> <out_dir> <ExportName> --palette
```
(extract_palette -> fit_to_mesh_target 2D rule-aware -> qa_v6 -> stylize_from_blueprint (Blender) -> measure_style + style_validator).

## V6 pipeline (spec 6.0) – anatomy first, details last

reference manifest → landmarks (head widths H) → skeleton (pivots at joints) → 18 primary masses (+ antler proxy) →
silhouette/proportion gate → face / antler graph / limbs / tail → attached accents → materials → multi-view QA →
pivot smoke test → technical validation → **human approval** → FBX. V5 files are untouched (backup:
`backups/v5_snapshot_2026-11-20.zip`); V6 uses its own blueprint (`blueprints/examples/purple_antler_brute_v6.json`,
written by `tools/make_purple_antler_brute_v6.py`), scene `CMG_<id>_v6` and output folders `output/working/<id>/v6_NN/`.

```python
import sys; R = r"<repo>"; sys.path[:0] = [R + r"\generator", R + r"\validation"]
import main; r = main.run_v6(R + r"\blueprints\examples\purple_antler_brute_v6.json", stage="final"); print(r["report_text"])
# stages: "blockout" (18 masses + antler proxies), "anatomy", "detail", "final" (candidate FBX if no hard failure)
# ONLY after the user approves a version:  main.approve_v6("purple_antler_brute", "v6_02", approved_by_user=True)
```

| Piece | Where |
|---|---|
| transform math (segment A→B, mirror S·M·S, rigid inverse) | `generator/anatomy_math.py` |
| solver + module registry, grounding, resolved blueprint | `generator/anatomy_solver.py` → `resolved_blueprint.json` (rebuilds without AI) |
| landmarks / skeleton / masses / face / antler graph / limbs+accents+tail | `landmark_builder`, `skeleton_builder`, `primary_mass_builder`, `face_generator`, `antler_branch_generator`, `limb_generator` |
| deformed_cube (opt-in, rejected unless `deformed_cube_approved_by_user`) | `generator/deformed_cube_builder.py` |
| exact ortho role-ID / mask raster (same cameras as Blender) | `generator/projection.py` |
| sockets / clusters / collisions, bounded patches | `generator/joint_connector.py`, `generator/silhouette_optimizer.py` |
| QA + hard gates (silhouette 25, anatomy 20, face 20, antler 15, geometry 10, color 5, pose 5) | `generator/qa_v6.py`, `validation/*_validator.py` |
| Blender run, mask/role-ID pass, smoke test, candidate export, approval | `generator/pipeline_v6.py` |
| contract | `schemas/monster_blueprint_v6.schema.json`, `blueprint_validator.validate_v6` |
| reference calibration (crops, masks, hand landmarks) | `references/monster_reference/<id>/calibration.json`, `tools/extract_reference_masks.py` |
| tests (spec 17 list) | `python -I -X utf8 tests/test_v6.py` |
| reference-first analysis: BiRefNet masks (local ComfyUI), proportion map, frozen 3/4 camera | `tools/comfy_rmbg.py`, `tools/reference_proportion_map.py`, `calibration.json → camera_fit` |
| 3D shape target from an AI sample model (exact metric silhouettes), automatic bounded fit | `tools/dump_mesh_target.py`, `generator/mesh_target.py`, `tools/fit_to_mesh_target.py`, `reference_manifest.mesh_target` |
| rigid-block skinned rig (armature, 1 bone per joint, 100 % weights) + FBX + pose test | `generator/rig_builder.py`, `pipeline_v6.export_rigged`, blueprint `rig.type = armature_rigid` |
| lessons for future models | `docs/NOTES_model_mau_tripo.md` |
| B/W silhouette compare + mismatch report (front, side, 3/4) | `validation/silhouette_metrics.py` → `silhouette_compare.png`, `mismatch_report.md` |

Status rules: the total score is an internal rubric, never a probability of matching the picture; it counts only after
calibration and every hard gate pass. A run is at best `AWAITING_HUMAN_APPROVAL`; nothing is `APPROVED` until the user
says so (`approve_v6` copies to `output/exports/<id>_v6/` + `references/approved_monsters/<id>/v6/`, never over V5).
Proportion gates use `proportion_ranges` measured on the character reference when present; the spec 6.0 seed ranges are
reported next to them (the user's sheet is far wider than the seed: arm span ~4.8 H vs 2.8–3.3 H).
Unity import is not verified by this tool (needs the Unity MCP); the FBX axis preset is the V5 legacy one.

---
*Everything below documents the V5 pipeline (`main.run`, blueprint v2), which still works unchanged.*

## Status

| Phase | What | Status |
|---|---|---|
| 1 | Structure, configs, schema, blueprint loader + validator (v1 + v2) | ✅ `python tests/test_validator.py` (18/18) |
| 2 | Central cube builder, multi-tone materials, pivots/hierarchy, grounding (min Z = 0), save .blend | ✅ deterministic |
| 3 | Monster collection + helpers collection, baked dimensions (object scale 1) | ✅ |
| 4 | Daylight rig (sun + sky fill + rim), studio floor + green checkerboard turf, three_quarter / gameplay_view / front / side cameras, clipping check, 2x2 contact sheet | ✅ |
| 5 | Validators: cube-only, cube count, hierarchy, proportion/stance, export | ✅ |
| 6 | Visual QA gate: weighted score (face 35 / silhouette 30 / spacing 20 / map 15) >= 90 % before export, `main.approve()` | ✅ |
| 7 | FBX export + re-import validation → `output/exports/<id>/` | ✅ drift 0.0 m |
| 8 | CLAUDE.md + SKILL.md + templates | ✅ |

## Blueprint format v2 (default)

- `schema_version: 2` (or any part using `dimensions`) selects v2.
- Units metres. **X = right, −Y = forward (monster faces −Y), +Z = up.**
- `position` is **local to the parent** (pivot or part); `dimensions` = full size; `rotation` = Euler XYZ degrees.
- Root `Monster_Root`; required pivots `Pivot_Body, Pivot_Head, Pivot_Jaw, Pivot_Arm_L/R, Pivot_Leg_L/R`.
- `"mirror_x": true` on a name ending in `_L` builds the `_R` twin (local x negated, Y/Z rotation negated).
- Palette: `primary_base, primary_light, primary_dark, secondary, accent_1, accent_2, eye, mouth, teeth`.
- Cube count: min 45, target 75, max 115 (aim for 60–95).
- Extra v2 checks: > 50% unrotated organic parts = error; a limb/horn part longer than 1.4 m = error.
- **7-layer face** (error): parts under `Pivot_Head` need roles brow, eye, snout, nose, jaw, tooth/fang/tusk (2–4), cheek, crest;
  warnings for an unangled brow, a brow that doesn't overhang the eyes, eyes above the brow line, fangs without outward tilt.
- **Wide antlers** (error): `antler` parts spread at least as wide as the shoulders; the segment nearest the skull leans >= 40° from vertical.
- **Connectivity** (error): every structural cube touches the body (one cluster); no packing depth required (spec 5.0 natural spacing).
  Accent roles (`stud`, `surface_plate`) may float. Checked on the blueprint and on the built objects (`generator/geometry.py`).
- **Coplanar faces** (warning): overlapping cubes that share a face plane (Cycles renders them as black streaks).
- **Tonal plates:** `"dither": {"faces": [...], "count": n, "proud": 0.06}` on a part adds primary_light / primary_dark plates in a staggered checker that step out of the face (generated by the loader, counted as cubes).

v1 blueprints (world-space `position`, `scale`, `mirror` on `Left` names, `<IdPascal>_` object prefix, root `Root`) still build unchanged; they use min count 1.

## Materials and rendering

- Principled BSDF, roughness 0.72, Specular IOR Level 0.25, emission 0.18 on `eye` and `accent_1`, flat shading (`config/style_config.json` → `material`).
- Daylight rig (`lights` + `preview`): sun `#FFFDF7`, energy 3.5, angle 3°; sky fill `#9EE8FF` from the world; white rim area light from the top-back.
  The world shows a separate backdrop colour to the camera (studio `#9ED9F5`, gameplay sky `#4DD8FF`), so the fill colour and the background are independent.
- Render engine: Cycles (denoised, 56 samples) when available, otherwise EEVEE with AO (distance 0.45, factor 1.0). The engine used is written to the report.
- Views (`render.views`, all perspective, distance fitted to the monster):
  - `three_quarter`: 35° azimuth, 18° elevation, 50 mm, studio floor (shadow catcher)
  - `gameplay_view`: 30° / 42°, 45 mm, always over the green checkerboard turf (`#68D629` / `#7CE838`, 2 m tiles); the run fails if the turf is missing
  - `front`, `side`: 85 mm; `back` and `top` are configured but not rendered by default
- Contact sheet: 2x2 grid of three_quarter, gameplay_view, front, side. A clipped view fails the run.

## Run

Offline (no Blender):

```bash
python -I -X utf8 generator/blueprint_validator.py blueprints/examples/*.json
python -I -X utf8 tests/test_validator.py
```

Inside Blender (Blender MCP `execute_blender_code`):

```python
import sys; R = r"D:\dev\Game\unity\RideADino_New\Tools\cube-monster-generator"
sys.path[:0] = [R + r"\generator", R + r"\validation"]
import main; print(main.run(R + r"\blueprints\examples\purple_antler_brute.json")["report_text"])
```

`main.run(path, version=None, render=True, save=True, export=None)` builds, checks and renders. With `require_visual_qa` (on) the FBX
waits for the visual QA: review the contact sheet against the reference, then

```python
main.approve(path, "vNN", {"face": 0-100, "silhouette": .., "spacing": .., "map": ..}, ["revision notes"])
```

>= 90 % → APPROVED, the FBX is exported from that build (its signature must still match) and checked; below → NEEDS_REVISION.
The QA record is saved as `reports/generation/<id>_vNN_qa.json` (and `output/exports/<id>/visual_qa.json` when approved).
Nothing is exported if any technical check fails.

## Outputs

- `output/working/<id>/vNN/<id>.blend` + `blueprint.json`
- `output/previews/<id>/vNN/{three_quarter,gameplay_view,front,side}.png` + `contact_sheet.png`
- `output/exports/<id>/<MonsterName>.fbx`, `<MonsterName>.blend`, `blueprint.json`, `contact_sheet.png`, `validation_report.json`
- `reports/generation/<id>_vNN.{json,txt}`, `reports/validation/<id>_vNN.json`

## FBX settings (departure from the spec)

`config/export_config.json` uses `axis_forward -Y`, `axis_up Z`, `apply_scale_options FBX_SCALE_ALL` and **`bake_space_transform: false`**.
Specs v2 and v4 ask for `bake_space_transform: true`, but in Blender 5.2 that turns the model 180° and imports it at scale 0.01
(2.7 m drift in the re-import test). With `false` + `FBX_SCALE_ALL` the round trip is exact (0.0 m drift) and Unity imports at scale 1.

## Rules enforced in code

- Blueprint: only `type: "cube"`, required fields, `#RRGGBB` colours, known material keys, vec3s, size/position limits, unique names, valid parents, no cycles, no unknown fields.
- Scene: every mesh under the root came from `cube_builder.create_cube`, is an 8-vertex / 6-quad box, no modifiers, flat shading; only meshes + empties under the root; no `.001` names.
- Hierarchy: root at origin, required pivots are empties, no orphans. Proportion: grounded (error); segmented limbs (notes); for brawler/brute body plans also hunch, head forward/low, heavy fists (notes).
- Export: FBX re-imports with the same names, parents and mesh count, no helpers, ≤ 1 mm drift.

`requirements.txt` is empty on purpose: everything runs on the Python bundled with Blender.

## Examples

- `purple_antler_brute` (89 cubes, v5 redesign, QA 90.7 % APPROVED in v09): 7-layer scowling face (overhanging brow, glowing eyes, stepped snout, dark nose, underbite jaw, upward tusks, flared cheeks, crest), antlers spreading wider than the shoulders, heavy forearms with yellow studs, cyan claws, short upturned tail.
- `crimson_flame_drake` (110 cubes; body 20% shorter, head / chest / dorsal spikes 1.5x; QA 75 % NEEDS_REVISION under v5: flat face, upright horns): quadruped boss dragon. Segmented neck, flame dorsal spikes, cream belly scales, curved horns, folded wings, sweeping tail with a cube flame. Front legs use `Pivot_Arm_L/R`, hind legs `Pivot_Leg_L/R`, plus `Pivot_Wing_L/R`.
- `purple_cube_beast` (v1, 24 cubes), `one_eyed_gobbler` (v1, 25 cubes): legacy format examples.
- `blueprints/generated/antler_brute.json` (v1, 148 cubes).

Note: the spec expects `references/style_reference.png` and `references/map_reference.png`. Neither is in the folder yet (the style reference was only shared in chat); add them to keep them with the project.
