"""Spec 6.0 section 08: antler branch generator (module "wide_branch_v6").

The antler is a graph of joints in head-local H units (params.antlers.nodes, left side); every edge becomes a
segment box from node to node with `overlap` extra length, so boxes overlap at shared nodes. The main beam
spreads sideways first, secondary branches rise; the right antler is the X mirror. Colours run dark root ->
cyan body -> light tips (params.antlers.materials per edge). In the blockout stage one proxy segment per side
(params.antlers.proxy_edge) stands in for the whole antler so its width can be checked early.
"""
import anatomy_math as am
import face_generator

MOD = "wide_branch_v6"


def _node_root(ctx, p):
    return am.apply(face_generator.head_frame(ctx), ctx.h(p))


def graph(params):
    nodes, edges = params["nodes"], params["edges"]
    for a, b in edges:
        if a not in nodes or b not in nodes: raise am.SolverError(f"antler edge {a}-{b} uses an unknown node")
        if not am.finite_vec3(nodes[a]) or not am.finite_vec3(nodes[b]): raise am.SolverError("antler nodes must be 3 finite numbers")
    root = params.get("root_node", "P0")
    adj = {n: [] for n in nodes}
    for a, b in edges: adj[a].append(b); adj[b].append(a)
    seen, stack, parent = {root}, [root], {root: None}
    while stack:                                    # connected + acyclic (tree) check
        n = stack.pop()
        for m in adj[n]:
            if m == parent[n]: continue
            if m in seen: raise am.SolverError(f"antler graph has a cycle at {m}")
            seen.add(m); parent[m] = n; stack.append(m)
    if seen != set(n for e in edges for n in e) | {root}: raise am.SolverError("antler graph is not connected")
    tips = [n for n in nodes if len(adj[n]) == 1 and n != root]
    return adj, tips


def build(ctx):
    if not ctx.stage_at_least("anatomy"): return
    p = ctx.params("antlers")
    graph(p)
    widths, mats = p["widths"], p.get("materials", ["cyan"] * len(p["edges"]))
    if len(widths) != len(p["edges"]) or len(mats) != len(p["edges"]): raise am.SolverError("antlers: one width and one material per edge")
    ov = p.get("overlap", 0.12) * ctx.H
    ids = {}
    for i, (a, b) in enumerate(p["edges"]):
        m, s = am.segment(_node_root(ctx, p["nodes"][a]), _node_root(ctx, p["nodes"][b]), widths[i] * ctx.H, widths[i] * ctx.H, ov + widths[i] * ctx.H * 0.5)
        pid = f"Antler_{a}{b}_L"
        prev = [ids[e] for e in ids if a in e]          # edges meeting at this segment's start node
        adj = prev if prev else ["Head_Cranium"]
        ctx.add(pid, "antler", "Pivot_Head", m, s, mats[i], MOD, adj, mirror=True)
        ids[(a, b)] = pid


def build_proxy(ctx, c):
    p = ctx.params("antlers")
    a, b = p.get("proxy_edge", ["P0", "P3"])
    m, s = am.segment(_node_root(ctx, p["nodes"][a]), _node_root(ctx, p["nodes"][b]), c["width"] * ctx.H, c["width"] * ctx.H, c["width"] * ctx.H)
    ctx.add("Antler_Proxy_L", "antler_proxy", "Pivot_Head", m, s, c["material"], MOD, ["Head_Cranium"], mirror=True)
