"""Scan ripped scenes for environment mesh usages (MeshFilter mesh + MeshRenderer materials).

Usage: python -I scan_env.py <src_assets_dir> <scene_rel> <out_json> [keyword_regex]
Writes {meshName: {meshGuid, mats:[[guid,name]...], count, scale:[x,y,z]}}.
"""
import os, re, sys, json
from collections import defaultdict

GUID_RE = re.compile(r'guid: ([0-9a-f]{32})')
DOC_RE = re.compile(r'^--- !u!(\d+) &(-?\d+)', re.M)


def main():
    src, scene, out = sys.argv[1], sys.argv[2], sys.argv[3]
    kw = re.compile(sys.argv[4] if len(sys.argv) > 4 else '.', re.I)
    guid2path = {}
    for dp, _, fs in os.walk(src):
        for f in fs:
            if f.endswith('.meta'):
                p = os.path.join(dp, f)
                with open(p, encoding='utf-8', errors='ignore') as fh:
                    m = GUID_RE.search(fh.read(300))
                if m:
                    guid2path[m.group(1)] = p[:-5]
    text = open(os.path.join(src, scene), encoding='utf-8', errors='ignore').read()
    parts = DOC_RE.split(text)
    docs = {}
    for i in range(1, len(parts) - 2, 3):
        docs[parts[i + 1]] = (int(parts[i]), parts[i + 2])
    filt, rend, tr = {}, {}, {}
    for fid, (cls, body) in docs.items():
        go = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', body)
        if not go:
            continue
        go = go.group(1)
        if cls == 33:
            m = re.search(r'm_Mesh: \{fileID: (-?\d+), guid: ([0-9a-f]{32})', body)
            if m:
                filt[go] = m.group(2)
        elif cls == 23:
            mats = re.findall(r'- \{fileID: \d+, guid: ([0-9a-f]{32})', body.split('m_Materials:')[1].split('m_StaticBatchInfo')[0]) if 'm_Materials:' in body else []
            rend[go] = mats
        elif cls == 4:
            s = re.search(r'm_LocalScale: \{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)\}', body)
            if s:
                tr[go] = [float(s.group(k)) for k in (1, 2, 3)]
    res = defaultdict(lambda: {'count': 0})
    for go, mg in filt.items():
        mp = guid2path.get(mg)
        if not mp:
            continue
        name = os.path.splitext(os.path.basename(mp))[0]
        if not kw.search(name):
            continue
        r = res[name]
        r['count'] += 1
        r['meshGuid'] = mg
        r['meshPath'] = os.path.relpath(mp, src).replace('\\', '/')
        if go in rend and 'mats' not in r:
            r['mats'] = [[g, os.path.basename(guid2path.get(g, '?'))] for g in rend[go]]
        if go in tr and 'scale' not in r:
            r['scale'] = tr[go]
    json.dump(res, open(out, 'w'), indent=1)
    for k, v in sorted(res.items(), key=lambda kv: -kv[1]['count']):
        print(v['count'], k, [m[1] for m in v.get('mats', [])], v.get('scale'))


main()
