# Silhouette mismatch report

Red = model only (too much), blue = reference only (missing). Bands are fractions of the
monster height from the ground; deltas are in head widths H (model minus reference).

## front  IoU 0.6076  confidence 0.6

- width/height ratio: model 0.6714 vs reference 0.8873

| feature | model H | reference H | delta |
|---|---|---|---|
| horn_spread | 3.411 | 4.031 | -0.62 |
| head_band | 2.636 | 4.574 | -1.938 |
| shoulder_band | 2.429 | 4.884 | -2.455 |
| arm_span | 3.695 | 4.884 | -1.189 |
| leg_band | 3.695 | 4.6 | -0.905 |
| leg_gap | 0.801 | 1.034 | -0.233 |

Worst height bands:
- 0.50-0.58: width -2.377 H (left edge -1.189, right edge -1.189)
- 0.42-0.50: width -1.912 H (left edge -0.956, right edge -0.956)
- 0.67-0.75: width -1.576 H (left edge -0.775, right edge -0.801)
- 0.33-0.42: width -1.447 H (left edge -0.724, right edge -0.724)

Largest mismatched regions:
- feet right: model missing mass here (extend / move out) (model-only 0 px, reference-only 1614 px) -> parts Fist_L, Forearm_B_L, Claw_C_L
- lower body right: model missing mass here (extend / move out) (model-only 0 px, reference-only 1598 px) -> parts Forearm_B_L, Forearm_A_L, UpperArm_L
- feet left: model missing mass here (extend / move out) (model-only 1 px, reference-only 1543 px) -> parts Fist_R, Forearm_B_R, Claw_C_R
- lower body left: model missing mass here (extend / move out) (model-only 0 px, reference-only 1543 px) -> parts Forearm_B_R, Forearm_A_R, UpperArm_R
- chest / arms right: model missing mass here (extend / move out) (model-only 0 px, reference-only 1432 px) -> parts Whisker_2_L, Whisker_1_L, Head_Cranium
- chest / arms left: model missing mass here (extend / move out) (model-only 0 px, reference-only 1423 px) -> parts Whisker_2_R, Whisker_1_R, Head_Cranium

## side  IoU 0.519  confidence 0.5

- width/height ratio: model 1.3067 vs reference 1.2331

| feature | model H | reference H | delta |
|---|---|---|---|
| horn_spread | 1.166 | 3.077 | -1.911 |
| head_band | 6.881 | 6.695 | +0.186 |
| shoulder_band | 7.151 | 6.779 | +0.372 |
| arm_span | 7.202 | 6.796 | +0.406 |
| leg_band | 4.581 | 5.376 | -0.795 |
| leg_gap | 1.319 | 0.981 | +0.338 |

Worst height bands:
- 0.75-0.83: width -4.886 H (left edge -3.669, right edge -1.217)
- 0.92-1.00: width -1.893 H (left edge -0.93, right edge -0.964)
- 0.83-0.92: width -1.691 H (left edge -0.727, right edge -0.964)
- 0.00-0.08: width -1.369 H (left edge -0.372, right edge -0.997)

Largest mismatched regions:
- horns / top right: model missing mass here (extend / move out) (model-only 0 px, reference-only 1943 px) -> parts Leaf_Antler1_R, Antler_P1B1_R
- chest / arms centre: model missing mass here (extend / move out) (model-only 0 px, reference-only 1905 px) -> parts Leaf_Neck1_R, Leaf_Back1_R, Leaf_Mid1_R
- chest / arms left: model missing mass here (extend / move out) (model-only 0 px, reference-only 1897 px) -> parts Tail_4, Leaf_Tuft2_R, Leaf_Tuft2_L
- chest / arms centre: model missing mass here (extend / move out) (model-only 0 px, reference-only 1656 px) -> parts Leaf_Neck1_R, Leaf_Back1_R, Leaf_Mid1_R
- feet right: model missing mass here (extend / move out) (model-only 1 px, reference-only 1584 px) -> parts Forearm_B_R, Fist_R, Claw_C_R
- head / shoulders right: model missing mass here (extend / move out) (model-only 0 px, reference-only 1432 px) -> parts Antler_P0P1_R, Antler_P1P2_R, Head_Cranium

## back  IoU 0.6156 (reported, not gated)  confidence 0.5

- width/height ratio: model 0.6714 vs reference 0.7418

| feature | model H | reference H | delta |
|---|---|---|---|
| horn_spread | 3.411 | 3.334 | +0.077 |
| head_band | 2.636 | 3.747 | -1.111 |
| shoulder_band | 2.429 | 3.514 | -1.085 |
| arm_span | 3.695 | 4.083 | -0.388 |
| leg_band | 3.695 | 4.083 | -0.388 |
| leg_gap | 0.801 | 0.0 | +0.801 |

Worst height bands:
- 0.67-0.75: width -1.137 H (left edge -0.569, right edge -0.569)
- 0.58-0.67: width -1.111 H (left edge -0.556, right edge -0.556)
- 0.92-1.00: width -0.594 H (left edge -0.297, right edge -0.297)
- 0.17-0.25: width -0.569 H (left edge -0.297, right edge -0.271)

Largest mismatched regions:
- horns / top centre: model missing mass here (extend / move out) (model-only 0 px, reference-only 1940 px) -> parts Antler_P1P2_L, Antler_P2P3_L
- horns / top centre: model missing mass here (extend / move out) (model-only 0 px, reference-only 1906 px) -> parts Antler_P1P2_R, Antler_P2P3_R
- feet left: model too big here (trim / move in) (model-only 1718 px, reference-only 0 px) -> parts Foot_L, Shin_L
- feet right: model too big here (trim / move in) (model-only 1691 px, reference-only 0 px) -> parts Foot_R, Shin_R
- feet centre: model missing mass here (extend / move out) (model-only 208 px, reference-only 1205 px) -> parts Foot_R, Thigh_R, Shin_R
- feet centre: model missing mass here (extend / move out) (model-only 265 px, reference-only 1124 px) -> parts Foot_L, Thigh_L, Shin_L

## top  IoU 0.65 (reported, not gated)  confidence 0.4

- width/height ratio: model 0.5117 vs reference 0.662

| feature | model H | reference H | delta |
|---|---|---|---|
| horn_spread | 2.603 | 4.598 | -1.995 |
| head_band | 3.685 | 4.767 | -1.082 |
| shoulder_band | 3.449 | 2.958 | +0.491 |
| arm_span | 3.516 | 2.958 | +0.558 |
| leg_band | 0.981 | 1.217 | -0.236 |
| leg_gap | 0.0 | 0.118 | -0.118 |

Worst height bands:
- 0.92-1.00: width -2.198 H (left edge -1.116, right edge -1.082)
- 0.83-0.92: width -1.995 H (left edge -1.031, right edge -0.964)
- 0.25-0.33: width +1.319 H (left edge +0.659, right edge +0.659)
- 0.17-0.25: width +1.082 H (left edge +0.541, right edge +0.541)

Largest mismatched regions:
- lower body left: model too big here (trim / move in) (model-only 1690 px, reference-only 0 px) -> parts Thigh_L, Abdomen, Pelvis
- lower body right: model too big here (trim / move in) (model-only 1661 px, reference-only 0 px) -> parts Thigh_R, Abdomen, Pelvis
- head / shoulders right: model missing mass here (extend / move out) (model-only 0 px, reference-only 1520 px) -> parts Fist_R
- head / shoulders left: model missing mass here (extend / move out) (model-only 0 px, reference-only 1519 px) -> parts Fist_L
- horns / top left: model missing mass here (extend / move out) (model-only 19 px, reference-only 1398 px) -> parts Whisker_2_L, Leaf_Cheek1_L, Claw_C_L
- horns / top right: model missing mass here (extend / move out) (model-only 31 px, reference-only 1360 px) -> parts Whisker_2_R, Leaf_Cheek1_R, Claw_B_R

