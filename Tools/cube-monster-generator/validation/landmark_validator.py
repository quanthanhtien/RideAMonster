"""Spec 6.0 sections 03-04 / 14 (anatomy): landmark sanity on the resolved skeleton + NME summary.

Sanity (pure geometry, root space): left joints at +X and mirrored on the right, chains run downward
(shoulder above elbow above wrist, hip above knee above ankle), head ahead of the neck and the neck ahead of
the chest (head pushed forward), tail behind the pelvis. NME per view comes from silhouette_validator
(same alignment) and is only meaningful when the reference annotation is verified by a human.
"""


def check(res, silhouette=None):
    lm, H = res["landmarks"], res["H_m"]
    items = []

    def item(name, ok, ev): items.append({"name": name, "ok": bool(ok), "evidence": ev})

    sym = [n for n in lm if n.endswith("_L") and (abs(lm[n][0] + lm[n[:-2] + "_R"][0]) > 1e-6 or lm[n][0] <= 0)]
    item("left joints at +X, mirrored right", not sym, sym or "ok")
    down = all(lm[f"shoulder_{s}"][2] > lm[f"elbow_{s}"][2] > lm[f"wrist_{s}"][2] and lm[f"hip_{s}"][2] > lm[f"knee_{s}"][2] > lm[f"ankle_{s}"][2] for s in "LR")
    item("limb chains run downward", down, "shoulder>elbow>wrist, hip>knee>ankle")
    item("head forward of neck, neck forward of chest", lm["head"][1] < lm["neck"][1] < lm["chest"][1],
         [round(lm[k][1] / H, 3) for k in ("head", "neck", "chest")])
    item("tail behind the pelvis", lm["tail_base"][1] > lm["pelvis"][1] and lm["tail_tip"][1] > lm["tail_base"][1], "ok")
    nme = {}
    if silhouette:
        for v, r in silhouette.get("views", {}).items():
            if "nme" in r: nme[v] = {"nme": r["nme"], "pass_0_08": r["nme_pass_0_08"], "verified_annotation": r["landmark_annotation"]["verified_by_human"]}
    if nme: item("landmark NME <= 0.08 H (per view)", all(x["pass_0_08"] for x in nme.values()), nme)
    errors = [f"landmark check failed: {i['name']} ({i['evidence']})" for i in items if not i["ok"]]
    return {"errors": errors, "warnings": ([] if all(x["verified_annotation"] for x in nme.values()) else
                                            ["reference landmarks are not human-verified: NME is a fit residual, not independent evidence"]) if nme else [],
            "items": items, "nme": nme, "score": round(100 * sum(i["ok"] for i in items) / len(items), 1)}
