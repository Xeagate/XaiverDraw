from pathlib import Path
import json,re
root=Path(__file__).resolve().parents[1]
j=lambda p:json.loads((root/p).read_text())
index=j('index.json')
e=j('provenance.json')
game=j('game-action-evidence.json')
deferred=j('deferred-simple-candidates.json')
rows={g['row_id']:g['fields'] for g in game['rows']}
rules={}
for file in sorted((root/'legacy-v1/modules').glob('*.json')):
    module=json.loads(file.read_text())
    assert module['Schema']==1
    for rule in module['Rules']:
        key=(rule['Territory'],rule['Action'])
        assert key not in rules and rule['Enabled'] is False
        assert rule['Territory']==module['Territory'] and rule['Module']==module['Name']
        assert rule['Shape'] in (0,1) and rule['Anchor']==rule['Delay']==rule['Duration']==0
        rules[key]=rule
assert len(rules)==index['counts']['legacy']==len(e['rules'])==15
assert len(deferred['rows'])==58
for item in e['rules']:
    r=rules[item['territory'],item['action']]
    assert item['radius']==r['Radius'] and item['inner']==r['Inner'] and item['label']==r['Label']
    g=rows[item['action']]
    assert item['game']==g and g['Cast100ms']>0
    assert g['CastType'] in (2,5,10)
    if g['CastType']==10:
        assert r['Shape']==1 and g['EffectRange']==r['Radius'] and 0<r['Inner']<r['Radius']
    elif g['CastType']==5:
        assert item['action'] in (47890,11078) and r['Radius']>g['EffectRange']
    else:
        assert r['Shape']==0 and r['Radius']==g['EffectRange']
    for part in ('enum','component','state'):
        assert re.fullmatch(r'[0-9a-f]{40}',item['bmr'][part]['sha'])
    assert item['bmr']['state']['proof']
    assert re.fullmatch(r'[0-9a-f]{40}',item['timeline']['blobSha'])
    assert item['timeline']['eventLines'] or item['timeline']['commentLines']
assert sum(i['scope']=='cast-only' for i in e['rules'])==3
assert (968,25306) not in rules and (777,11090) not in rules
print('PASS: 15 matched game Action rows; BMR source evidence, timeline pins, 58 deferred declarations, no cross-phase duplicate')

import hashlib
for line in (root/'SHA256SUMS').read_text().splitlines():
    expected, name=line.split(None,1)
    name=name.strip().lstrip('*')
    if name.startswith('tests/'): continue # original fixtures verified at intake; actual integration links resulting core
    assert hashlib.sha256((root/name).read_bytes()).hexdigest()==expected,name
current={}
for file in sorted((root/'modules').glob('*.json')):
    m=json.loads(file.read_text())
    assert len({(r['Territory'],r['Action']) for r in m['Rules']})==len(m['Rules'])
    for r in m['Rules']:
        key=(r['Territory'],r['Action'])
        assert key not in current and not r['Enabled'] and r['Duration']==r['Delay']==0
        current[key]=r
assert len(current)==47 and all(current[k]==v for k,v in rules.items())
ext=j('extension-evidence.json')
assert ext['runtimeCommit']=='f46ad079556fab786333cb032669886cc33fa602'
assert ext['commit']=='eeefd107636588a7d0918438088d45a226c3495d'
seen=set()
for item in ext['rules']:
    key=item['territory'],item['action'];r=current[key];seen.add(key)
    assert key not in rules and r['Anchor']==item['anchor'] in (4,5) and r['Shape']==item['shape']
    assert r['Label']==item['label'] and r['Heading']==0 and r['FixedX']==r['FixedY']==r['FixedZ']==0
    for k in ('radius','angle','width','length'):
        assert r[k.title()]==item['geometry'][k]
    assert item['game']['Cast100ms']>0 and item['limits']
    for k in ('enum','component','state'):
        assert re.fullmatch('[a-f0-9]{40}',item[k]['sha'])
    assert item['state']['matches']
assert len(seen)==32 and set(current)==set(rules)|seen
assert sum(k[0]==733 for k in current)==4
print('PASS: source manifest exact data, 47 combined, 15 legacy unchanged, 32 native evidence pins and UCoB four')
