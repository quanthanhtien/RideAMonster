# Silhouette mismatch report

Red = model only (too much), blue = reference only (missing). Bands are fractions of the
monster height from the ground; deltas are in head widths H (model minus reference).

## front  IoU 0.871  confidence 1.0

- width/height ratio: model 1.0546 vs reference 1.0933

| feature | model H | reference H | delta |
|---|---|---|---|
| horn_spread | 4.472 | 4.398 | +0.074 |
| head_band | 2.965 | 3.138 | -0.173 |
| shoulder_band | 4.101 | 4.509 | -0.408 |
| arm_span | 5.485 | 5.645 | -0.16 |
| leg_band | 5.485 | 5.559 | -0.074 |
| leg_gap | 0.84 | 0.791 | +0.049 |

Worst height bands:
- 0.58-0.67: width -0.494 H (left edge -0.309, right edge -0.185)
- 0.42-0.50: width -0.259 H (left edge -0.136, right edge -0.124)
- 0.75-0.83: width +0.173 H (left edge +0.074, right edge +0.099)
- 0.08-0.17: width -0.161 H (left edge -0.086, right edge -0.074)

Largest mismatched regions:
- lower body left: model too big here (trim / move in) (model-only 1520 px, reference-only 0 px) -> parts UpperArm_R, Shoulder_R, Chest
- lower body right: model too big here (trim / move in) (model-only 1520 px, reference-only 0 px) -> parts UpperArm_L, Shoulder_L, Chest
- chest / arms left: model missing mass here (extend / move out) (model-only 124 px, reference-only 731 px) -> parts Chest, Stud_Shoulder_R
- feet left: model missing mass here (extend / move out) (model-only 277 px, reference-only 516 px) -> parts Shin_R, Foot_R, Forearm_B_R
- feet right: model missing mass here (extend / move out) (model-only 287 px, reference-only 451 px) -> parts Shin_L, Foot_L, Forearm_B_L
- chest / arms right: model missing mass here (extend / move out) (model-only 135 px, reference-only 504 px) -> parts Chest, Stud_Shoulder_L, Antler_P0P1_L

## side  IoU 0.8113  confidence 1.0

- width/height ratio: model 1.0544 vs reference 1.0434

| feature | model H | reference H | delta |
|---|---|---|---|
| horn_spread | 1.404 | 1.074 | +0.33 |
| head_band | 4.058 | 3.457 | +0.601 |
| shoulder_band | 4.247 | 4.365 | -0.118 |
| arm_span | 5.486 | 5.391 | +0.095 |
| leg_band | 4.283 | 4.07 | +0.213 |
| leg_gap | 1.133 | 0.92 | +0.213 |

Worst height bands:
- 0.25-0.33: width -0.684 H (left edge +0.024, right edge -0.708)
- 0.50-0.58: width +0.625 H (left edge +0.413, right edge +0.212)
- 0.58-0.67: width +0.625 H (left edge +0.507, right edge +0.118)
- 0.75-0.83: width +0.354 H (left edge +0.13, right edge +0.224)

Largest mismatched regions:
- chest / arms right: model too big here (trim / move in) (model-only 1563 px, reference-only 0 px) -> parts Head_Cranium, Snout_Upper, Brow_R
- chest / arms left: model too big here (trim / move in) (model-only 1409 px, reference-only 5 px) -> parts Spine_3, Spine_2
- chest / arms right: model too big here (trim / move in) (model-only 688 px, reference-only 616 px) -> parts Jaw_Lower, Head_Cranium, UpperArm_R
- lower body left: model missing mass here (extend / move out) (model-only 396 px, reference-only 881 px) -> parts Tail_2, Spine_5, Tail_1
- feet right: model missing mass here (extend / move out) (model-only 0 px, reference-only 934 px) -> parts Fist_R, Claw_C_R, Forearm_B_R
- head / shoulders right: model too big here (trim / move in) (model-only 835 px, reference-only 0 px) -> parts Head_Cranium, Brow_R, Crest

## back  IoU 0.871 (reported, not gated)  confidence 1.0

- width/height ratio: model 1.0546 vs reference 1.0933

| feature | model H | reference H | delta |
|---|---|---|---|
| horn_spread | 4.472 | 4.398 | +0.074 |
| head_band | 2.965 | 3.138 | -0.173 |
| shoulder_band | 4.101 | 4.509 | -0.408 |
| arm_span | 5.485 | 5.645 | -0.16 |
| leg_band | 5.485 | 5.559 | -0.074 |
| leg_gap | 0.84 | 0.791 | +0.049 |

Worst height bands:
- 0.58-0.67: width -0.494 H (left edge -0.185, right edge -0.309)
- 0.42-0.50: width -0.259 H (left edge -0.124, right edge -0.136)
- 0.75-0.83: width +0.173 H (left edge +0.099, right edge +0.074)
- 0.08-0.17: width -0.161 H (left edge -0.074, right edge -0.086)

Largest mismatched regions:
- lower body left: model too big here (trim / move in) (model-only 1520 px, reference-only 0 px) -> parts Abdomen, UpperArm_L, Chest
- lower body right: model too big here (trim / move in) (model-only 1520 px, reference-only 0 px) -> parts Abdomen, UpperArm_R, Chest
- chest / arms right: model missing mass here (extend / move out) (model-only 123 px, reference-only 717 px) -> parts Chest, Stud_Shoulder_R
- feet left: model missing mass here (extend / move out) (model-only 282 px, reference-only 496 px) -> parts Shin_L, Foot_L, Forearm_B_L
- feet right: model missing mass here (extend / move out) (model-only 282 px, reference-only 472 px) -> parts Shin_R, Foot_R, Forearm_B_R
- chest / arms left: model missing mass here (extend / move out) (model-only 136 px, reference-only 512 px) -> parts Chest, Stud_Shoulder_L

## top  IoU 0.9087  confidence 1.0

- width/height ratio: model 1.0 vs reference 1.0482

| feature | model H | reference H | delta |
|---|---|---|---|
| horn_spread | 5.485 | 5.559 | -0.074 |
| head_band | 5.485 | 5.485 | +0.0 |
| shoulder_band | 4.916 | 4.953 | -0.037 |
| arm_span | 5.139 | 5.028 | +0.111 |
| leg_band | 0.593 | 0.63 | -0.037 |
| leg_gap | 0.0 | 0.0 | +0.0 |

Worst height bands:
- 0.42-0.50: width +0.84 H (left edge +0.42, right edge +0.42)
- 0.17-0.25: width -0.741 H (left edge -0.371, right edge -0.371)
- 0.33-0.42: width -0.247 H (left edge -0.124, right edge -0.124)
- 0.75-0.83: width -0.161 H (left edge -0.074, right edge -0.086)

Largest mismatched regions:
- chest / arms left: model too big here (trim / move in) (model-only 617 px, reference-only 233 px) -> parts Chest, Shin_L, Thigh_L
- chest / arms right: model too big here (trim / move in) (model-only 618 px, reference-only 232 px) -> parts Chest, Shin_R, Thigh_R
- chest / arms left: model too big here (trim / move in) (model-only 672 px, reference-only 63 px) -> parts Chest, UpperArm_L, Shoulder_L
- chest / arms right: model too big here (trim / move in) (model-only 672 px, reference-only 63 px) -> parts Chest, UpperArm_R, Shoulder_R
- horns / top right: model too big here (trim / move in) (model-only 405 px, reference-only 104 px) -> parts Forearm_B_R, Claw_C_R, Fist_R
- horns / top centre: model too big here (trim / move in) (model-only 443 px, reference-only 0 px) -> parts Brow_L, Nose, Jaw_Lower

## three_quarter  IoU 0.8865 (reported, not gated)  confidence 1.0

- width/height ratio: model 0.8671 vs reference 0.8497

| feature | model H | reference H | delta |
|---|---|---|---|
| horn_spread | 3.698 | 3.901 | -0.203 |
| head_band | 3.546 | 4.002 | -0.456 |
| shoulder_band | 4.559 | 4.39 | +0.169 |
| arm_span | 5.066 | 4.964 | +0.102 |
| leg_band | 1.604 | 1.553 | +0.051 |
| leg_gap | 0.0 | 0.0 | +0.0 |

Worst height bands:
- 0.58-0.67: width -0.439 H (left edge -0.051, right edge -0.388)
- 0.67-0.75: width +0.22 H (left edge +0.118, right edge +0.101)
- 0.83-0.92: width -0.152 H (left edge -0.135, right edge -0.017)
- 0.92-1.00: width -0.152 H (left edge -0.034, right edge -0.118)

Largest mismatched regions:
- lower body centre: model missing mass here (extend / move out) (model-only 45 px, reference-only 554 px) -> parts UpperArm_R, Thigh_R, Shin_R
- lower body left: model too big here (trim / move in) (model-only 468 px, reference-only 12 px) -> parts Forearm_B_R, UpperArm_R, Forearm_A_R
- chest / arms right: model missing mass here (extend / move out) (model-only 20 px, reference-only 373 px) -> parts Chest, Tail_1, Tail_2
- lower body left: model missing mass here (extend / move out) (model-only 91 px, reference-only 250 px) -> parts Fist_R, Forearm_B_L, Claw_C_R
- horns / top left: model missing mass here (extend / move out) (model-only 0 px, reference-only 280 px) -> parts Antler_P2P3_R
- lower body left: model too big here (trim / move in) (model-only 279 px, reference-only 0 px) -> parts Forearm_B_R, Fist_R

