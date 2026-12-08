"""Copy ripped Unity assets + all their GUID dependencies into this project, keeping GUIDs.

Usage: python -I collect_deps.py <src_assets_dir> <dst_dir_in_project> <root1> [<root2> ...]
Roots are paths relative to src_assets_dir (files or folders).
Scripts (.cs/.dll), ripped dummy URP/TMP/Hidden shaders and ScriptableObject data are skipped.
Materials pointing at a skipped URP shader are rewritten to the real URP package shader.
"""
import os, re, sys, shutil, json

TEXT_EXT = {'.unity', '.prefab', '.mat', '.asset', '.controller', '.overrideController', '.anim',
            '.physicMaterial', '.physicsMaterial', '.mask', '.renderTexture', '.cubemap', '.lighting', '.playable'}
SKIP_EXT = {'.cs', '.dll'}
GUID_RE = re.compile(r'guid: ([0-9a-f]{32})')

# real URP package shaders (fileID 4800000)
URP_SHADERS = {
    'Universal Render Pipeline/Lit': '933532a4fcc9baf4fa0491de14d08ed7',
    'Universal Render Pipeline/Simple Lit': '8d2bb70cbf9db8d4da26e15b26e74248',
    'Universal Render Pipeline/Unlit': '650dd9526735d5b46b79224bc6e94025',
    'Universal Render Pipeline/Baked Lit': '0ca6dca7396eb48e5849247ffd444914',
    'Universal Render Pipeline/Particles/Unlit': '0406db5a14f94604a8c57ccfbc9f3b46',
    'Universal Render Pipeline/Particles/Lit': 'b7839dad95683814aa64166edc107ae2',
    'Universal Render Pipeline/Particles/Simple Lit': '8516d7a69675844a7a0b7095af7c46af',
    'Universal Render Pipeline/Terrain/Lit': '69c1f799e772cb6438f56c23efccb782',
    'Universal Render Pipeline/Nature/SpeedTree8': '99134b1f0c27d54469a840832a28fadf',
}


def shader_name(path):
    try:
        with open(path, encoding='utf-8', errors='ignore') as f:
            m = re.match(r'\s*Shader\s+"([^"]+)"', f.read(400))
            return m.group(1) if m else None
    except OSError:
        return None


def main():
    src, dst, roots = sys.argv[1], sys.argv[2], sys.argv[3:]
    src = os.path.abspath(src)
    guid2path = {}
    for dp, _, fs in os.walk(src):
        for f in fs:
            if f.endswith('.meta'):
                p = os.path.join(dp, f)
                with open(p, encoding='utf-8', errors='ignore') as fh:
                    m = GUID_RE.search(fh.read(300))
                if m:
                    guid2path[m.group(1)] = p[:-5]

    def is_skipped_shader(p):
        if not p.endswith('.shader'):
            return False
        n = shader_name(p) or ''
        if n in ('Universal Render Pipeline/AutoTiling Lit', 'Shader Graphs/Galaxy', 'Shader Graphs/ScrollMoving'):
            return False
        return n.startswith(('Universal Render Pipeline', 'Hidden', 'TextMeshPro', 'Shader Graphs', 'Legacy Shaders', 'Sprites', 'UI/', 'Graphy'))

    todo, seen = [], set()
    for r in roots:
        rp = os.path.join(src, r)
        if os.path.isdir(rp):
            for dp, _, fs in os.walk(rp):
                todo += [os.path.join(dp, f) for f in fs if not f.endswith('.meta')]
        else:
            todo.append(rp)

    skipped_shader_guids = {}
    custom_shaders = {}
    missing = 0
    while todo:
        p = todo.pop()
        if p in seen or not os.path.isfile(p):
            continue
        ext = os.path.splitext(p)[1]
        if ext in SKIP_EXT:
            continue
        if is_skipped_shader(p):
            continue
        # ScriptableObject data (MonoBehaviour assets) are not needed except fonts/sprite atlases referenced natively
        if ext == '.asset' and os.sep + 'MonoBehaviour' + os.sep in p:
            continue
        seen.add(p)
        if p.endswith('.shader'):
            custom_shaders[shader_name(p)] = os.path.relpath(p, src)
        if ext in TEXT_EXT:
            with open(p, encoding='utf-8', errors='ignore') as fh:
                txt = fh.read()
            for g in set(GUID_RE.findall(txt)):
                q = guid2path.get(g)
                if q is None:
                    missing += 1
                    continue
                if q.endswith('.shader') and is_skipped_shader(q):
                    skipped_shader_guids[g] = shader_name(q)
                todo.append(q)

    copied = 0
    remapped = 0
    for p in sorted(seen):
        rel = os.path.relpath(p, src)
        out = os.path.join(dst, rel)
        os.makedirs(os.path.dirname(out), exist_ok=True)
        if p.endswith('.mat'):
            with open(p, encoding='utf-8', errors='ignore') as fh:
                txt = fh.read()
            def sub(m):
                nonlocal remapped
                g = m.group(2)
                name = skipped_shader_guids.get(g)
                if name in URP_SHADERS:
                    remapped += 1
                    return 'm_Shader: {fileID: 4800000, guid: %s, type: 3}' % URP_SHADERS[name]
                return m.group(0)
            txt = re.sub(r'm_Shader: \{fileID: (-?\d+), guid: ([0-9a-f]{32}), type: \d\}', sub, txt)
            with open(out, 'w', encoding='utf-8', newline='\n') as fh:
                fh.write(txt)
        else:
            shutil.copy2(p, out)
        if os.path.exists(p + '.meta'):
            shutil.copy2(p + '.meta', out + '.meta')
        copied += 1

    unmapped = sorted({n for n in skipped_shader_guids.values() if n not in URP_SHADERS})
    print(json.dumps({'copied': copied, 'materials_remapped': remapped, 'unresolved_guid_refs': missing,
                      'custom_shaders_copied': custom_shaders, 'skipped_unmapped_shaders': unmapped}, indent=1))


if __name__ == '__main__':
    main()
