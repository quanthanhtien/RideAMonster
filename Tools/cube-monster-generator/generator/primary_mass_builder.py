"""Spec 6.0 section 06: primary mass blockout (module "brawler_v6").

18 blocks: pelvis, abdomen, chest, cranium, shoulder x2, upper arm x2, forearm x2, fist x2, thigh x2, shin x2,
foot x2 - all built from landmarks (segments run joint -> joint, so limbs follow the skeleton). In the
blockout stage each antler is a single proxy segment (width check only); from the anatomy stage on the
forearm is split into two growing blocks by limb_generator and the antler graph replaces the proxy.
Sizes in blueprint params are in head widths (H).
"""
import anatomy_math as am

MOD = "brawler_v6"
DEFAULTS = {
    "pelvis": {"size": [1.25, 0.95, 0.55], "offset": [0, 0, 0], "material": "base"},
    "abdomen": {"width": 1.15, "depth": 1.0, "overlap": 0.35, "from": 0.0, "material": "shadow"},
    "chest": {"size": [1.6, 1.15, 0.95], "offset": [0, 0, 0], "material": "base"},
    "shoulder": {"size": [0.85, 0.85, 0.8], "offset": [0, 0, 0], "rot": [0, -12, 0], "material": "light"},
    "upper_arm": {"width": 0.75, "depth": 0.78, "overlap": 0.3, "material": "base"},
    "forearm": {"width": 1.05, "depth": 1.0, "overlap": 0.2, "material": "base"},
    "fist": {"size": [1.0, 0.85, 0.6], "offset": [0, -0.08, -0.28], "rot": [-8, 0, 0], "material": "shadow"},
    "thigh": {"width": 0.62, "depth": 0.68, "overlap": 0.2, "material": "base"},
    "shin": {"width": 0.55, "depth": 0.6, "overlap": 0.15, "material": "shadow"},
    "foot": {"size": [0.62, 0.85, 0.24], "offset": [0, -0.15, -0.1], "material": "shadow"},
    "antler_proxy": {"width": 0.26, "material": "cyan"},
}


def cfg(ctx, key):
    d = dict(DEFAULTS[key]); d.update(ctx.params("blockout").get(key, {}))
    return d


def spine_frame(ctx):
    """Chest / abdomen orientation: local +Z along pelvis -> chest (torso lean), local X = +X."""
    m, _ = am.segment(ctx.lm["pelvis"], ctx.lm["chest"], 1, 1)
    return am.rot3(m)


def build(ctx):
    lm, H = ctx.lm, ctx.H
    r_spine = spine_frame(ctx)
    c = cfg(ctx, "pelvis")
    ctx.add("Pelvis", "pelvis", "Pivot_Pelvis", ctx.local(am.translation(lm["pelvis"]), c["offset"]), ctx.h(c["size"]), c["material"], MOD)
    c = cfg(ctx, "abdomen")
    m, s = am.segment(am.lerp(lm["pelvis"], lm["chest"], c.get("from", 0.0)), lm["chest"], c["width"] * H, c["depth"] * H, c["overlap"] * H)
    ctx.add("Abdomen", "abdomen", "Pivot_Spine", m, s, c["material"], MOD, ["Pelvis"])
    c = cfg(ctx, "chest")
    ctx.add("Chest", "chest", "Pivot_Chest", ctx.local(am.from_rot(r_spine, lm["chest"]), c["offset"]), ctx.h(c["size"]), c["material"], MOD, ["Abdomen"])
    face = {p["id"]: p for p in ctx.params("face").get("parts", [])}
    cr = face.get("Head_Cranium")
    if cr is None: raise am.SolverError("face params need a 'Head_Cranium' part (role cranium)")
    import face_generator
    face_generator.add_part(ctx, cr)

    if ctx.stage == "blockout":
        c = cfg(ctx, "forearm")
        m, s = am.segment(lm["elbow_L"], lm["wrist_L"], c["width"] * H, c["depth"] * H, c["overlap"] * H)
        ctx.add("Forearm_L", "forearm", "Pivot_Elbow_L", m, s, c["material"], MOD, ["UpperArm_L"], mirror=True)
    c = cfg(ctx, "shoulder")
    ctx.add("Shoulder_L", "shoulder", "Pivot_Shoulder_L", ctx.local(am.translation(lm["shoulder_L"]), c["offset"], c["rot"]), ctx.h(c["size"]),
            c["material"], MOD, ["Chest"], mirror=True)
    c = cfg(ctx, "upper_arm")
    m, s = am.segment(lm["shoulder_L"], lm["elbow_L"], c["width"] * H, c["depth"] * H, c["overlap"] * H)
    ctx.add("UpperArm_L", "upper_arm", "Pivot_Shoulder_L", m, s, c["material"], MOD, ["Shoulder_L"], mirror=True)
    c = cfg(ctx, "fist")
    fore = "Forearm_L" if ctx.stage == "blockout" else "Forearm_B_L"
    ctx.add("Fist_L", "fist", "Pivot_Wrist_L", ctx.local(am.translation(lm["wrist_L"]), c["offset"], c["rot"]), ctx.h(c["size"]), c["material"], MOD,
            [fore], mirror=True)
    c = cfg(ctx, "thigh")
    m, s = am.segment(lm["hip_L"], lm["knee_L"], c["width"] * H, c["depth"] * H, c["overlap"] * H)
    ctx.add("Thigh_L", "thigh", "Pivot_Hip_L", m, s, c["material"], MOD, ["Pelvis"], mirror=True)
    c = cfg(ctx, "shin")
    m, s = am.segment(lm["knee_L"], lm["ankle_L"], c["width"] * H, c["depth"] * H, c["overlap"] * H)
    ctx.add("Shin_L", "shin", "Pivot_Knee_L", m, s, c["material"], MOD, ["Thigh_L"], mirror=True)
    c = cfg(ctx, "foot")
    ctx.add("Foot_L", "foot", "Pivot_Ankle_L", ctx.local(am.translation(lm["ankle_L"]), c["offset"]), ctx.h(c["size"]), c["material"], MOD,
            ["Shin_L"], mirror=True)

    if ctx.stage == "blockout" and ctx.bp.get("modules", {}).get("antlers"):
        import antler_branch_generator
        antler_branch_generator.build_proxy(ctx, cfg(ctx, "antler_proxy"))
