# Silhouette mismatch report

Red = model only (too much), blue = reference only (missing). Bands are fractions of the
monster height from the ground; deltas are in head widths H (model minus reference).

## front  IoU 0.7931  confidence 0.6

- width/height ratio: model 1.024 vs reference 1.0481
- landmark NME 0.1195 H (annotations not human-verified)

| feature | model H | reference H | delta |
|---|---|---|---|
| horn_spread | 3.692 | 3.517 | +0.175 |
| head_band | 2.95 | 2.713 | +0.237 |
| shoulder_band | 3.259 | 3.342 | -0.083 |
| arm_span | 4.394 | 4.497 | -0.103 |
| leg_band | 4.394 | 4.486 | -0.092 |
| leg_gap | 0.887 | 0.67 | +0.217 |

Worst height bands:
- 0.58-0.67: width +0.433 H (left edge +0.052, right edge +0.382)
- 0.42-0.50: width -0.32 H (left edge -0.196, right edge -0.124)
- 0.92-1.00: width +0.278 H (left edge +0.093, right edge +0.186)
- 0.75-0.83: width +0.175 H (left edge +0.052, right edge +0.124)

Largest mismatched regions:
- horns / top right: model too big here (trim / move in) (model-only 944 px, reference-only 836 px) -> parts Antler_B1B2_L
- chest / arms left: model too big here (trim / move in) (model-only 846 px, reference-only 252 px) -> parts Shoulder_R, Antler_P0P1_R, Stud_Shoulder_R
- horns / top left: model missing mass here (extend / move out) (model-only 242 px, reference-only 805 px) -> parts Antler_P3P4_R, Antler_B1B2_R, Antler_P3C1_R
- horns / top right: model missing mass here (extend / move out) (model-only 0 px, reference-only 1037 px) -> parts Antler_P2B1_L, Antler_P1P2_L, Crest
- chest / arms right: model too big here (trim / move in) (model-only 767 px, reference-only 192 px) -> parts Shoulder_L, Cheek_L, Antler_P0P1_L
- lower body right: model too big here (trim / move in) (model-only 851 px, reference-only 99 px) -> parts Chest, Thigh_L, Forearm_B_L

## side  IoU 0.7799  confidence 0.45

- width/height ratio: model 0.9202 vs reference 0.8826
- landmark NME 0.1369 H (annotations not human-verified)

| feature | model H | reference H | delta |
|---|---|---|---|
| horn_spread | 1.256 | 1.277 | -0.021 |
| head_band | 2.452 | 2.362 | +0.09 |
| shoulder_band | 2.905 | 3.015 | -0.11 |
| arm_span | 3.94 | 3.779 | +0.161 |
| leg_band | 2.925 | 2.573 | +0.352 |
| leg_gap | 0.412 | 0.402 | +0.01 |

Worst height bands:
- 0.67-0.75: width -0.533 H (left edge -0.472, right edge -0.06)
- 0.83-0.92: width -0.271 H (left edge -0.211, right edge -0.06)
- 0.75-0.83: width -0.251 H (left edge -0.191, right edge -0.06)
- 0.33-0.42: width -0.181 H (left edge -0.392, right edge +0.211)

Largest mismatched regions:
- feet centre: model too big here (trim / move in) (model-only 941 px, reference-only 477 px) -> parts Foot_R, Shin_R, Toe_B_R
- horns / top centre: model missing mass here (extend / move out) (model-only 0 px, reference-only 1164 px) -> parts Antler_P2P3_R, Antler_P3P4_R, Antler_P1P2_R
- feet right: model too big here (trim / move in) (model-only 916 px, reference-only 171 px) -> parts Fist_R, Toe_B_R
- lower body left: model missing mass here (extend / move out) (model-only 0 px, reference-only 1030 px) -> parts Tail_2, Spine_5, Tail_1
- feet centre: model missing mass here (extend / move out) (model-only 1 px, reference-only 1002 px) -> parts Forearm_B_R, Fist_R, Toe_B_R
- head / shoulders centre: model missing mass here (extend / move out) (model-only 3 px, reference-only 972 px) -> parts Spine_2, Spine_3, Antler_P1P2_R

## three_quarter  IoU 0.7665 (reported, not gated)  confidence 0.4

- width/height ratio: model 1.0523 vs reference 1.0193

| feature | model H | reference H | delta |
|---|---|---|---|
| horn_spread | 3.717 | 3.341 | +0.376 |
| head_band | 3.023 | 2.917 | +0.106 |
| shoulder_band | 3.27 | 3.235 | +0.035 |
| arm_span | 4.493 | 4.352 | +0.141 |
| leg_band | 4.435 | 4.329 | +0.106 |
| leg_gap | 0.718 | 0.565 | +0.153 |

Worst height bands:
- 0.92-1.00: width +1.153 H (left edge +0.506, right edge +0.647)
- 0.83-0.92: width +0.459 H (left edge +0.388, right edge +0.071)
- 0.75-0.83: width +0.294 H (left edge +0.223, right edge +0.071)
- 0.50-0.58: width +0.235 H (left edge +0.153, right edge +0.082)

Largest mismatched regions:
- horns / top left: model too big here (trim / move in) (model-only 1354 px, reference-only 93 px) -> parts Antler_P3C1_R, Antler_P3P4_R, Antler_B1B2_R
- horns / top right: model too big here (trim / move in) (model-only 1103 px, reference-only 195 px) -> parts Antler_P3C1_L, Antler_P3P4_L, Antler_B1B2_L
- horns / top left: model too big here (trim / move in) (model-only 1074 px, reference-only 161 px) -> parts Antler_P3C1_R, Antler_P2P3_R, Antler_B1B2_R
- horns / top left: model missing mass here (extend / move out) (model-only 5 px, reference-only 1138 px) -> parts Antler_P2B1_R, Antler_B1B2_R, Antler_P1P2_R
- head / shoulders right: model too big here (trim / move in) (model-only 893 px, reference-only 0 px) -> parts Antler_P1P2_L, Antler_P2P3_L, Antler_P2B1_L
- lower body left: model too big here (trim / move in) (model-only 801 px, reference-only 84 px) -> parts Forearm_B_R, Forearm_A_R, Thigh_R

