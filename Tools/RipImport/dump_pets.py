import os,re,json
src='D:/dev/Secret/Asset/Steal-Escape-Egg-Speed_1.26_apkcube/ExportedProject/Assets'
proj='Assets/_Game/Ripped/StealEscape'
g2p={}
for dp,_,fs in os.walk(src):
  for f in fs:
    if f.endswith('.meta'):
      m=re.search(r'guid: (\w{32})',open(os.path.join(dp,f),encoding='utf8',errors='ignore').read(300))
      if m: g2p[m.group(1)]=os.path.relpath(os.path.join(dp,f[:-5]),src).replace(os.sep,'/')
def val(t,k):
  m=re.search(r'\n  '+k+r': (.*)',t); return m.group(1).strip() if m else None
def ref(t,k):
  m=re.search(r'\n  '+k+r': \{fileID: -?\d+, guid: (\w{32})',t); return g2p.get(m.group(1)) if m else None
md=src+'/MonoBehaviour'
pets={}
for f in os.listdir(md):
  if f.startswith('PetConfig') and f.endswith('.asset'):
    t=open(os.path.join(md,f),encoding='utf8').read()
    g=re.search(r'guid: (\w{32})',open(os.path.join(md,f+'.meta'),encoding='utf8').read()).group(1)
    pets[g]=dict(id=val(t,'petId'),name=val(t,'petName'),rarity=int(val(t,'rarityType') or 0),prefab=ref(t,'prefab'),icon=ref(t,'icon'),income=float(val(t,'income') or 0),spawn=float(val(t,'spawnChance') or 0),cash=float(val(t,'cashReward') or 0),speed=float(val(t,'speedReward') or 0))
zones=[]
for f in os.listdir(md):
  if re.match(r'ZoneConfig( \d+)?(_0)?\.asset$',f) or f=='ZoneConfig Event.asset':
    t=open(os.path.join(md,f),encoding='utf8').read()
    ids=re.findall(r'- \{fileID: 11400000, guid: (\w{32})',t.split('petConfigs:')[1].split('weaponReward')[0]) if 'petConfigs:' in t else []
    zones.append(dict(file=f,index=val(t,'index'),name=val(t,'zoneName'),speedReq=val(t,'speedPointRequired'),speed=val(t,'speedActual'),speedMax=val(t,'speedActualMax'),pets=[pets[i] for i in ids if i in pets]))
zones.sort(key=lambda z:(z['file'].endswith('_0.asset'),int(z['index'] or 99)))
used=set(p['id'] for z in zones for p in z['pets'])
extra=[p for p in pets.values() if p['id'] not in used]
missing=[p for z in zones for p in z['pets'] if not p['prefab'] or not os.path.exists(proj+'/'+p['prefab'])]
json.dump(dict(zones=zones,extra=extra),open('Tools/RipImport/steal_escape_zones.json','w'),indent=1)
for z in zones:
  print(z['file'],z['index'],z['name'],'req',z['speedReq'],'spd',z['speed'],'-',', '.join(f"{p['name']}[r{p['rarity']},${p['income']:.0f},{p['spawn']}%]" for p in z['pets']))
print('extra pets not in zones:',[(p['name'],p['rarity'],p['prefab']) for p in extra])
print('missing prefabs in project:',len(missing),[(p['name'],p['prefab']) for p in missing][:10])
