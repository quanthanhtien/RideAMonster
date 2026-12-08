"""Spec 6.0 section 07: face generator (module "brute_face_v6").

Head-local frame: origin at the cranium centre (the `head` landmark), -Y forward, optional `head_pitch_deg`.
Each face part in blueprint params.face.parts = {id, role, center [H], size [H], rot [deg], material,
owner "head" | "jaw", mirror, adjacency, stage}. Parts owned by "jaw" (lower jaw, fangs) are parented to
Pivot_Jaw so the fangs always follow the jaw. *_L parts with mirror=True get their _R twin; rotations about
Y/Z flip sign on the mirror (S @ M @ S), so an angry brow tilt (outer end up) stays symmetric.
Rules checked by validation/face_validator.py: two brows, both eyes visible in front + gameplay, a real mouth
gap (mouth backing only fills behind it), 2-4 fangs on the jaw, protruding nose, flared cheeks, crest.
"""
import anatomy_math as am

MOD = "brute_face_v6"
OWNERS = {"head": "Pivot_Head", "jaw": "Pivot_Jaw"}


def head_frame(ctx):
    pitch = ctx.params("face").get("head_pitch_deg", 0.0)
    return am.from_rot(am.euler_deg([pitch, 0, 0]), ctx.lm["head"])


def add_part(ctx, spec):
    owner = OWNERS.get(spec.get("owner", "head"))
    if owner is None: raise am.SolverError(f"{spec['id']}: face owner must be 'head' or 'jaw'")
    m = ctx.local(head_frame(ctx), spec["center"], spec.get("rot", [0, 0, 0]))
    return ctx.add(spec["id"], spec["role"], owner, m, ctx.h(spec["size"]), spec["material"], MOD, spec.get("adjacency", []), spec.get("mirror", False))


def build(ctx):
    if not ctx.stage_at_least("anatomy"): return
    for spec in ctx.params("face").get("parts", []):
        if spec["id"] == "Head_Cranium": continue            # added with the primary masses
        if spec.get("stage") and not ctx.stage_at_least(spec["stage"]): continue
        add_part(ctx, spec)
