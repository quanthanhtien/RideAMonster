"""For each wanted mesh name, find the materials it is rendered with anywhere in the ripped project.

Usage: python -I find_mesh_mats.py <src_assets_dir> <out_json> <meshName> [<meshName> ...]
Prints meshName -> [(matName, shaderName)], writes {meshName: {meshPath, mats:[matPath]}}.
"""
import os, re, sys, json

GUID_RE = re.compile(r'guid: ([0-9a-f]{32})')
DOC_RE = re.compile(r'^--- !u!(\d+) &(-?\d+)', re.M)


def main():
    src, out, wanted = sys.argv[1], sys.argv[2], sys.argv[3:]
    guid2path, name2guid = {}, {}
    files = []
    for dp, _, fs in os.walk(src):
        for f in fs:
            p = os.path.join(dp, f)
            if f.endswith('.meta'):
                with open(p, encoding='utf-8', errors='ignore') as fh:
                    m = GUID_RE.search(fh.read(300))
                if m:
                    guid2path[m.group(1)] = p[:-5]
                    if p.endswith('.asset.meta') and os.sep + 'Mesh' + os.sep in p:
                        name2guid[os.path.basename(p)[:-11]] = m.group(1)
            elif f.endswith(('.unity', '.prefab')):
                files.append(p)
    want = {name2guid[n]: n for n in wanted if n in name2guid}
    missing = [n for n in wanted if n not in name2guid]
    if missing:
        print('missing meshes:', missing)
    found = {}
    for fp in files:
        text = open(fp, encoding='utf-8', errors='ignore').read()
        if not any(g in text for g in want):
            continue
        parts = DOC_RE.split(text)
        filt, rend = {}, {}
        for i in range(1, len(parts) - 2, 3):
            cls, body = int(parts[i]), parts[i + 2]
            go = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', body)
            if not go:
                continue
            if cls == 33:
                m = re.search(r'm_Mesh: \{fileID: -?\d+, guid: ([0-9a-f]{32})', body)
                if m and m.group(1) in want:
                    filt[go.group(1)] = m.group(1)
            elif cls in (23, 137) and 'm_Materials:' in body:
                seg = body.split('m_Materials:')[1]
                seg = re.split(r'\n  m_\w+:', seg)[0]
                rend[go.group(1)] = GUID_RE.findall(seg)
        for go, mg in filt.items():
            n = want[mg]
            if n in found or not rend.get(go):
                continue
            found[n] = {'meshPath': os.path.relpath(guid2path[mg], src).replace('\\', '/'),
                        'mats': [os.path.relpath(guid2path[g], src).replace('\\', '/') for g in rend[go] if g in guid2path],
                        'from': os.path.relpath(fp, src)}
    for g, n in want.items():
        if n not in found:
            found[n] = {'meshPath': os.path.relpath(guid2path[g], src).replace('\\', '/'), 'mats': [], 'from': None}
    for n, v in found.items():
        info = []
        for mp in v['mats']:
            t = open(os.path.join(src, mp), encoding='utf-8', errors='ignore').read()
            sg = re.search(r'm_Shader: \{fileID: -?\d+, guid: ([0-9a-f]{32})', t)
            sh = '?'
            if sg and sg.group(1) in guid2path:
                h = open(guid2path[sg.group(1)], encoding='utf-8', errors='ignore').read(200)
                mm = re.match(r'\s*Shader\s+"([^"]+)"', h)
                sh = mm.group(1) if mm else os.path.basename(guid2path[sg.group(1)])
            info.append((os.path.basename(mp), sh))
        print(n, info)
    json.dump(found, open(out, 'w'), indent=1)


main()
