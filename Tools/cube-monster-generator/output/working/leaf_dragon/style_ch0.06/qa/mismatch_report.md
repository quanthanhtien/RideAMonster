# Silhouette mismatch report

Red = model only (too much), blue = reference only (missing). Bands are fractions of the
monster height from the ground; deltas are in head widths H (model minus reference).

## front  IoU 0.7852  confidence 0.6

- width/height ratio: model 0.8122 vs reference 0.8873

| feature | model H | reference H | delta |
|---|---|---|---|
| horn_spread | 3.573 | 3.844 | -0.271 |
| head_band | 3.105 | 4.361 | -1.256 |
| shoulder_band | 3.031 | 4.657 | -1.626 |
| arm_span | 4.263 | 4.657 | -0.394 |
| leg_band | 4.263 | 4.386 | -0.123 |
| leg_gap | 0.0 | 0.986 | -0.986 |

Worst height bands:
- 0.50-0.58: width -1.922 H (left edge -0.961, right edge -0.961)
- 0.42-0.50: width -1.478 H (left edge -0.739, right edge -0.739)
- 0.33-0.42: width -0.887 H (left edge -0.444, right edge -0.444)
- 0.67-0.75: width -0.739 H (left edge -0.357, right edge -0.382)

Largest mismatched regions:
- feet centre: model too big here (trim / move in) (model-only 2045 px, reference-only 0 px) -> parts Tail_1, Shin_R, Foot_R
- feet centre: model too big here (trim / move in) (model-only 2011 px, reference-only 0 px) -> parts Tail_1, Shin_L, Foot_L
- horns / top left: model too big here (trim / move in) (model-only 1067 px, reference-only 225 px) -> parts Leaf_Antler_Out_R, Antler_P2P3_R
- horns / top right: model too big here (trim / move in) (model-only 1041 px, reference-only 215 px) -> parts Leaf_Antler_Out_L, Antler_P2P3_L
- lower body left: model missing mass here (extend / move out) (model-only 127 px, reference-only 765 px) -> parts Forearm_B_R, UpperArm_R
- lower body right: model missing mass here (extend / move out) (model-only 123 px, reference-only 763 px) -> parts Forearm_B_L, UpperArm_L

## side  IoU 0.7682  confidence 0.5

- width/height ratio: model 1.3067 vs reference 1.2331

| feature | model H | reference H | delta |
|---|---|---|---|
| horn_spread | 4.391 | 2.938 | +1.453 |
| head_band | 6.764 | 6.392 | +0.372 |
| shoulder_band | 6.86 | 6.473 | +0.387 |
| arm_span | 6.877 | 6.489 | +0.388 |
| leg_band | 5.504 | 5.133 | +0.371 |
| leg_gap | 0.936 | 0.936 | +0.0 |

Worst height bands:
- 0.92-1.00: width -1.566 H (left edge -0.791, right edge -0.775)
- 0.75-0.83: width -1.049 H (left edge -0.339, right edge -0.71)
- 0.67-0.75: width -0.726 H (left edge -0.097, right edge -0.63)
- 0.25-0.33: width +0.581 H (left edge +0.113, right edge +0.468)

Largest mismatched regions:
- horns / top right: model missing mass here (extend / move out) (model-only 4 px, reference-only 1376 px) -> parts Antler_P1P2_R, Antler_P2P3_R, Leaf_Mane_2
- head / shoulders right: model missing mass here (extend / move out) (model-only 0 px, reference-only 1128 px) -> parts Brow_R, Crest, Whisker_2_R
- lower body left: model too big here (trim / move in) (model-only 852 px, reference-only 5 px) -> parts Leaf_Mane_6, Tail_2, Tail_1
- chest / arms right: model too big here (trim / move in) (model-only 503 px, reference-only 321 px) -> parts Snout_Upper, Whisker_2_R, Nose
- feet left: model too big here (trim / move in) (model-only 695 px, reference-only 119 px) -> parts Tail_1, Foot_R
- horns / top right: model missing mass here (extend / move out) (model-only 370 px, reference-only 401 px) -> parts Leaf_Antler_Out_R, Leaf_Antler_Top_R, Antler_P2P3_R

## back  IoU 0.7691 (reported, not gated)  confidence 0.5

- width/height ratio: model 0.8122 vs reference 0.7418

| feature | model H | reference H | delta |
|---|---|---|---|
| horn_spread | 3.573 | 3.178 | +0.395 |
| head_band | 3.105 | 3.573 | -0.468 |
| shoulder_band | 3.031 | 3.351 | -0.32 |
| arm_span | 4.263 | 3.893 | +0.37 |
| leg_band | 4.263 | 3.893 | +0.37 |
| leg_gap | 0.0 | 0.0 | +0.0 |

Worst height bands:
- 0.58-0.67: width -0.764 H (left edge -0.382, right edge -0.382)
- 0.00-0.08: width +0.678 H (left edge +0.333, right edge +0.345)
- 0.83-0.92: width +0.419 H (left edge +0.222, right edge +0.197)
- 0.08-0.17: width +0.37 H (left edge +0.185, right edge +0.185)

Largest mismatched regions:
- feet left: model too big here (trim / move in) (model-only 1747 px, reference-only 0 px) -> parts Foot_L, Shin_L, Tail_1
- feet right: model too big here (trim / move in) (model-only 1701 px, reference-only 0 px) -> parts Foot_R, Shin_R, Tail_1
- head / shoulders left: model too big here (trim / move in) (model-only 1276 px, reference-only 175 px) -> parts Antler_P0P1_L, Leaf_Head_Side_L, Chest
- feet right: model too big here (trim / move in) (model-only 1450 px, reference-only 0 px) -> parts Fist_R, Forearm_A_R, Forearm_B_R
- head / shoulders right: model too big here (trim / move in) (model-only 1246 px, reference-only 184 px) -> parts Antler_P0P1_R, Leaf_Head_Side_R, Chest
- feet left: model too big here (trim / move in) (model-only 1411 px, reference-only 0 px) -> parts Fist_L, Forearm_A_L, Forearm_B_L

## top  IoU 0.8357 (reported, not gated)  confidence 0.4

- width/height ratio: model 0.6197 vs reference 0.662

| feature | model H | reference H | delta |
|---|---|---|---|
| horn_spread | 4.262 | 4.391 | -0.129 |
| head_band | 4.262 | 4.552 | -0.29 |
| shoulder_band | 3.551 | 2.825 | +0.726 |
| arm_span | 3.874 | 2.825 | +1.049 |
| leg_band | 1.259 | 1.162 | +0.097 |
| leg_gap | 0.0 | 0.113 | -0.113 |

Worst height bands:
- 0.92-1.00: width -2.002 H (left edge -1.017, right edge -0.985)
- 0.50-0.58: width +0.791 H (left edge +0.387, right edge +0.404)
- 0.25-0.33: width +0.678 H (left edge +0.339, right edge +0.339)
- 0.42-0.50: width -0.355 H (left edge -0.178, right edge -0.178)

Largest mismatched regions:
- lower body left: model too big here (trim / move in) (model-only 885 px, reference-only 48 px) -> parts Abdomen, Pelvis, Swirl_Tail_L
- lower body right: model too big here (trim / move in) (model-only 889 px, reference-only 28 px) -> parts Abdomen, Pelvis, Thigh_R
- chest / arms right: model too big here (trim / move in) (model-only 758 px, reference-only 11 px) -> parts Antler_P0P1_R, UpperArm_R, Leaf_Antler_Top_R
- chest / arms left: model too big here (trim / move in) (model-only 752 px, reference-only 11 px) -> parts Antler_P0P1_L, UpperArm_L, Leaf_Antler_Top_L
- horns / top right: model missing mass here (extend / move out) (model-only 63 px, reference-only 427 px) -> parts Snout_Upper, Claw_A_R, Chest
- horns / top left: model missing mass here (extend / move out) (model-only 65 px, reference-only 423 px) -> parts Snout_Upper, Claw_A_L, Chest

