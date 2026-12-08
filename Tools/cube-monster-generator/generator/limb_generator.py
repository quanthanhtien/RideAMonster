"""Spec 6.0 section 09: limbs, torso detail, tail (modules "heavy_forearm_v6" and "short_segmented_v6").

heavy_forearm_v6 (anatomy stage): forearm split into two blocks of growing size along elbow -> wrist (strict
cube taper), neck block bridging chest and cranium.
Accents (detail stage, params.limbs.accents): every accent is placed relative to a HOST part: `at` is a point
in the host's half-extents (-1..1 per local axis, +-1 = on that face), moved `sink` H back towards the host
centre so it is embedded (never floating). The accent inherits the host's pivot owner and declares the host as
its socket. Covers claws, toe claws, studs, chest plates, pupils, dorsal spines (spines follow the spine line
because their hosts are neck -> chest -> abdomen -> pelvis -> tail).
short_segmented_v6: tail polyline tail_base -> (mid, lifted by mid_offset) -> tail_tip, one box per span.
"""
import anatomy_math as am

MOD_L, MOD_T = "heavy_forearm_v6", "short_segmented_v6"


def build_limbs(ctx):
    if not ctx.stage_at_least("anatomy"): return
    p, lm, H = ctx.params("limbs"), ctx.lm, ctx.H
    t = p.get("forearm_split", 0.5)
    fa, fb = p.get("forearm_a", {"width": 0.92, "depth": 0.9}), p.get("forearm_b", {"width": 1.1, "depth": 1.05})
    mid = am.lerp(lm["elbow_L"], lm["wrist_L"], t)
    ov = p.get("forearm_overlap", 0.22) * H
    m, s = am.segment(lm["elbow_L"], mid, fa["width"] * H, fa["depth"] * H, ov)
    ctx.add("Forearm_A_L", "forearm", "Pivot_Elbow_L", m, s, fa.get("material", "base"), MOD_L, ["UpperArm_L"], mirror=True)
    m, s = am.segment(mid, lm["wrist_L"], fb["width"] * H, fb["depth"] * H, ov)
    ctx.add("Forearm_B_L", "forearm", "Pivot_Elbow_L", m, s, fb.get("material", "light"), MOD_L, ["Forearm_A_L"], mirror=True)
    n = p.get("neck", {"width": 0.75, "depth": 0.7, "from": 0.3, "to": 0.55, "overlap": 0.1})
    a = am.lerp(lm["chest"], lm["neck"], n.get("from", 0.3)); b = am.lerp(lm["neck"], lm["head"], n.get("to", 0.55))
    m, s = am.segment(a, b, n["width"] * H, n["depth"] * H, n.get("overlap", 0.1) * H)
    ctx.add("Neck", "neck", "Pivot_Neck", m, s, n.get("material", "shadow"), MOD_L, ["Chest", "Head_Cranium"])


def build_accents(ctx):
    """Called by the solver after ALL modules ran (hosts such as Tail_1 exist by then)."""
    if not ctx.stage_at_least("detail"): return
    for acc in ctx.params("limbs").get("accents", []):
        attach(ctx, acc)


def attach(ctx, acc):
    host = ctx.by_id.get(acc["host"])
    if host is None: raise am.SolverError(f"accent {acc['id']}: host '{acc['host']}' does not exist (socket missing)")
    if acc.get("mirror") and host["id"].endswith("_R"):   # *_L hosts or symmetric centre hosts (mirror = S @ M @ S is exact)
        raise am.SolverError(f"accent {acc['id']}: mirrored accents need a *_L or centre host")
    half = [d / 2.0 for d in host["dimensions"]]
    at = acc["at"]
    local = [at[i] * half[i] for i in range(3)]
    sink = acc.get("sink", 0.03) * ctx.H
    n = am.length(at)
    if n > 1e-9: local = [local[i] - at[i] / n * sink for i in range(3)]
    m = am.mul(host["matrix"], am.from_rot(am.euler_deg(acc.get("rot", [0, 0, 0])), local))
    return ctx.add(acc["id"], acc["role"], host["owner"], m, ctx.h(acc["size"]), acc["material"], MOD_L, [host["id"]], acc.get("mirror", False))


def build_tail(ctx):
    if not ctx.stage_at_least("anatomy"): return
    p, lm, H = ctx.params("tail"), ctx.lm, ctx.H
    if p.get("points"):                         # long / curled tails: explicit polyline in root-space H between base and tip
        pts = [lm["tail_base"]] + [ctx.h(q) for q in p["points"]] + [lm["tail_tip"]]
    else:
        mid = am.add(am.lerp(lm["tail_base"], lm["tail_tip"], p.get("mid_t", 0.5)), ctx.h(p.get("mid_offset", [0, 0, 0.15])))
        pts = [lm["tail_base"], mid, lm["tail_tip"]]
    segs = p.get("segments", [{"width": 0.55, "depth": 0.6, "material": "base"}, {"width": 0.42, "depth": 0.45, "material": "shadow"}])
    prev = "Pelvis"
    for i, sg in enumerate(segs[:len(pts) - 1]):
        m, s = am.segment(pts[i], pts[i + 1], sg["width"] * H, sg["depth"] * H, sg.get("overlap", 0.2) * H)
        pid = f"Tail_{i + 1}"
        ctx.add(pid, "tail", "Pivot_Tail", m, s, sg.get("material", "base"), MOD_T, [prev]); prev = pid
    tip = p.get("tip")
    if tip:
        d = am.normalize(am.sub(pts[-1], pts[-2]))
        m, s = am.segment(pts[-1], am.add(pts[-1], am.scale(d, tip["length"] * H)), tip["width"] * H, tip["depth"] * H, tip.get("overlap", 0.15) * H)
        ctx.add("Tail_Tip", "tail", "Pivot_Tail", m, s, tip.get("material", "cyan_tip"), MOD_T, [prev])
