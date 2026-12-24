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
for file in sorted((root/'modules').glob('*.json')):
    module=json.loads(file.read_text())
    assert module['Schema']==1
    for rule in module['Rules']:
        key=(rule['Territory'],rule['Action'])
        assert key not in rules and rule['Enabled'] is False
        assert rule['Territory']==module['Territory'] and rule['Module']==module['Name']
        assert rule['Shape'] in (0,1) and rule['Anchor']==rule['Delay']==rule['Duration']==0
        rules[key]=rule
assert len(rules)==index['counts']['rules']==len(e['rules'])==15
assert len(deferred['rows'])==index['counts']['deferredDirectDeclarations']==58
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
