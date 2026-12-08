"""Build order for pivots and parts so every parent exists before its children (deterministic)."""


def build_order(items, root="Root"):
    """items: dicts with 'name' and 'parent'. Returns them parents-first, otherwise in blueprint order."""
    by_name = {it["name"]: it for it in items}
    done, out = {root}, []

    def visit(it, stack=()):
        if it["name"] in done: return
        if it["name"] in stack: raise ValueError(f"Parent cycle at '{it['name']}'")
        par = it["parent"]
        if par not in done and par in by_name: visit(by_name[par], stack + (it["name"],))
        done.add(it["name"]); out.append(it)

    for it in items: visit(it)
    return out
