# Silhouette mismatch report

Red = model only (too much), blue = reference only (missing). Bands are fractions of the
monster height from the ground; deltas are in head widths H (model minus reference).

## front  IoU 0.8684  confidence 0.6

- width/height ratio: model 1.0047 vs reference 1.0472
- landmark NME 0.2073 H (annotations not human-verified)

| feature | model H | reference H | delta |
|---|---|---|---|
| horn_spread | 3.723 | 3.53 | +0.193 |
| head_band | 2.787 | 2.716 | +0.071 |
| shoulder_band | 3.194 | 3.143 | +0.051 |
| arm_span | 4.333 | 4.516 | -0.183 |
| leg_band | 4.333 | 4.506 | -0.173 |
| leg_gap | 0.753 | 0.671 | +0.082 |

Worst height bands:
- 0.42-0.50: width -0.336 H (left edge -0.193, right edge -0.142)
- 0.92-1.00: width +0.315 H (left edge +0.112, right edge +0.203)
- 0.08-0.17: width -0.183 H (left edge -0.092, right edge -0.092)
- 0.00-0.08: width -0.173 H (left edge -0.092, right edge -0.081)

Largest mismatched regions:
- horns / top right: model too big here (trim / move in) (model-only 1041 px, reference-only 39 px) -> parts Antler_P3P4_L, Antler_P3C1_L, Antler_B1B2_L
- horns / top right: model too big here (trim / move in) (model-only 777 px, reference-only 198 px) -> parts Antler_B1B2_L, Antler_P2B1_L
- chest / arms right: model too big here (trim / move in) (model-only 931 px, reference-only 0 px) -> parts Shoulder_L, Cheek_L, Cheek_Tip_L
- horns / top left: model missing mass here (extend / move out) (model-only 208 px, reference-only 635 px) -> parts Antler_P3P4_R, Antler_B1B2_R, Antler_P2B1_R
- chest / arms left: model too big here (trim / move in) (model-only 469 px, reference-only 272 px) -> parts UpperArm_R, Shoulder_R
- horns / top left: model too big here (trim / move in) (model-only 668 px, reference-only 0 px) -> parts Antler_P2B1_R, Antler_P2P3_R, Antler_P0P1_R

## side  IoU 0.8349  confidence 0.45

- width/height ratio: model 0.9437 vs reference 0.8826
- landmark NME 0.2215 H (annotations not human-verified)

| feature | model H | reference H | delta |
|---|---|---|---|
| horn_spread | 1.377 | 1.286 | +0.091 |
| head_band | 2.663 | 2.38 | +0.283 |
| shoulder_band | 3.017 | 3.038 | -0.021 |
| arm_span | 4.071 | 3.807 | +0.264 |
| leg_band | 2.724 | 2.592 | +0.132 |
| leg_gap | 0.405 | 0.405 | +0.0 |

Worst height bands:
- 0.33-0.42: width +0.284 H (left edge +0.02, right edge +0.263)
- 0.42-0.50: width +0.192 H (left edge +0.061, right edge +0.132)
- 0.50-0.58: width +0.192 H (left edge +0.061, right edge +0.132)
- 0.25-0.33: width +0.162 H (left edge +0.132, right edge +0.03)

Largest mismatched regions:
- feet right: model too big here (trim / move in) (model-only 1024 px, reference-only 138 px) -> parts Fist_R
- feet centre: model missing mass here (extend / move out) (model-only 364 px, reference-only 788 px) -> parts Shin_R, Foot_R, Forearm_B_R
- chest / arms right: model too big here (trim / move in) (model-only 880 px, reference-only 2 px) -> parts Jaw_Lower, Snout_Upper, Fang_R
- feet right: model too big here (trim / move in) (model-only 633 px, reference-only 220 px) -> parts Fist_R, Claw_C_R, Claw_B_R
- head / shoulders centre: model too big here (trim / move in) (model-only 567 px, reference-only 164 px) -> parts Shoulder_R, Antler_P0P1_R, Antler_P2P3_R
- feet left: model too big here (trim / move in) (model-only 516 px, reference-only 215 px) -> parts Foot_R, Shin_R

## three_quarter  IoU 0.82 (reported, not gated)  confidence 0.4

- width/height ratio: model 1.035 vs reference 1.0189

| feature | model H | reference H | delta |
|---|---|---|---|
| horn_spread | 3.713 | 3.398 | +0.315 |
| head_band | 2.966 | 2.954 | +0.012 |
| shoulder_band | 3.211 | 3.293 | -0.082 |
| arm_span | 4.483 | 4.413 | +0.07 |
| leg_band | 4.483 | 4.39 | +0.093 |
| leg_gap | 0.584 | 0.595 | -0.011 |

Worst height bands:
- 0.92-1.00: width +1.144 H (left edge +0.514, right edge +0.63)
- 0.83-0.92: width +0.327 H (left edge +0.327, right edge +0.0)
- 0.00-0.08: width +0.093 H (left edge +0.035, right edge +0.058)
- 0.08-0.17: width +0.093 H (left edge +0.058, right edge +0.035)

Largest mismatched regions:
- horns / top left: model too big here (trim / move in) (model-only 1205 px, reference-only 0 px) -> parts Antler_P3P4_R, Antler_P3C1_R, Antler_B1B2_R
- horns / top right: model too big here (trim / move in) (model-only 1007 px, reference-only 118 px) -> parts Antler_P3P4_L, Antler_P3C1_L, Antler_B1B2_L
- horns / top right: model missing mass here (extend / move out) (model-only 91 px, reference-only 867 px) -> parts Antler_P3P4_L, Antler_B1B2_L, Antler_P3P4_R
- horns / top left: model too big here (trim / move in) (model-only 911 px, reference-only 0 px) -> parts Antler_P2P3_R, Antler_P3C1_R, Antler_P3P4_R
- horns / top centre: model missing mass here (extend / move out) (model-only 26 px, reference-only 785 px) -> parts Antler_P2B1_R, Antler_P0P1_R, Antler_P2B1_L
- lower body left: model too big here (trim / move in) (model-only 746 px, reference-only 46 px) -> parts Forearm_B_R, Fist_R, Shin_R

