"""Resolve hashed (CRC32) bone paths in a ripped AnimationClip by walking every Transform hierarchy
found in the source project's scenes/prefabs and hashing each relative path.

Usage: python -I resolve_anim_paths.py <src_assets_dir> <clip.anim> <out_json>
Writes [{path, euler:[x,y,z]}] for the euler curves (first key) with resolved bone paths.
"""
import os, re, sys, json, zlib

DOC_RE = re.compile(r'^--- !u!(\d+) &(-?\d+)', re.M)


def load_hierarchies(src):
    paths = set()
    for dp, _, fs in os.walk(src):
        for f in fs:
            if not f.endswith(('.prefab', '.unity')):
                continue
            text = open(os.path.join(dp, f), encoding='utf-8', errors='ignore').read()
            if 'Hips' not in text and 'hips' not in text.lower():
                continue
            parts = DOC_RE.split(text)
            names, tparent, tgo = {}, {}, {}
            for i in range(1, len(parts) - 2, 3):
                cls, fid, body = int(parts[i]), parts[i + 1], parts[i + 2]
                if cls == 1:
                    m = re.search(r'm_Name: (.*)', body)
                    if m:
                        names[fid] = m.group(1).strip()
                elif cls == 4:
                    g = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', body)
                    p = re.search(r'm_Father: \{fileID: (-?\d+)\}', body)
                    if g:
                        tgo[fid] = g.group(1)
                        tparent[fid] = p.group(1) if p else '0'
            for t in tgo:
                chain = []
                cur = t
                while cur in tgo and len(chain) < 40:
                    chain.append(names.get(tgo[cur], '?'))
                    cur = tparent.get(cur, '0')
                chain.reverse()
                # every suffix relative to any ancestor
                for k in range(len(chain)):
                    paths.add('/'.join(chain[k:]))
    return paths


def main():
    src, clip, out = sys.argv[1], sys.argv[2], sys.argv[3]
    text = open(clip, encoding='utf-8', errors='ignore').read()
    euler = text.split('m_EulerCurves:')[1].split('m_PositionCurves:')[0]
    entries = re.findall(r'value: \{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)\}.*?path: (\S+)', euler, re.S)
    table = {}
    for p in load_hierarchies(src):
        table[str(zlib.crc32(p.encode('utf-8')))] = p
    res, unresolved = [], []
    seen = set()
    for x, y, z, path in entries:
        if path in seen:
            continue
        seen.add(path)
        key = path
        m = re.match(r'path_0x([0-9A-F]+)_', path)
        if m:
            key = str(int(m.group(1), 16))
        name = table.get(key)
        if name is None:
            unresolved.append(path)
        res.append({'hash': path, 'path': name, 'euler': [float(x), float(y), float(z)]})
    json.dump(res, open(out, 'w'), indent=1)
    for r in res:
        print(r['path'], r['euler'])
    print('unresolved', len(unresolved), 'of', len(res))


main()
