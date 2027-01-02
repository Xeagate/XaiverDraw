"""Offline integrity test for the SDK-produced local candidate ZIP."""
import json
import pathlib
import sys
import zipfile

package = pathlib.Path(sys.argv[1])
with zipfile.ZipFile(package) as z:
    assert z.testzip() is None
    names = set(z.namelist())
    for name in names:
        p = pathlib.PurePosixPath(name)
        assert not p.is_absolute() and '..' not in p.parts and '\\' not in name
    assert {'XaiverDraw.dll', 'XaiverDraw.Core.dll', 'XaiverDraw.json', 'LICENSE-BossModReborn.txt','UltimatePack-README.md','UCoB-Hazard-Evidence.md','UCoB-Party-Shared-Evidence.md','UCoB-Neutral-Evidence.md','BMR-Reference-V1.md','Layout-Replay-Editing.md','Splatoon-Local-Import.md','UCoB-Spawned-Objects-039-Evidence.md','Own-Outline-Budget.md'} <= names
    manifest=json.loads(z.read('XaiverDraw.json'))
    assert manifest['InternalName']=='XaiverDraw'
    assert manifest['Author']=='Xaiver｜Maintained by Xiaoye'
    assert manifest['RepoUrl']=='https://github.com/Xeagate/XaiverDraw'
    assert manifest['DalamudApiLevel']==15
    expected=sys.argv[2] if len(sys.argv)>2 else '0.1.22.0'
    assert manifest['AssemblyVersion']==expected
    if expected in ('0.1.23.0','0.1.24.0','0.1.25.0','0.1.26.0','0.1.27.0','0.1.28.0','0.1.29.0','0.1.30.0','0.1.31.0','0.1.32.0','0.1.33.0','0.1.34.0','0.1.35.0'): assert 'Field-Waymarks.md' in names
    if expected in ('0.1.24.0','0.1.25.0','0.1.26.0','0.1.27.0','0.1.28.0','0.1.29.0','0.1.30.0','0.1.31.0','0.1.32.0','0.1.33.0','0.1.34.0','0.1.35.0'): assert 'Field-Waymark-Log.md' in names
    if expected in ('0.1.25.0','0.1.26.0','0.1.27.0','0.1.28.0','0.1.29.0','0.1.30.0','0.1.31.0','0.1.32.0','0.1.33.0','0.1.34.0','0.1.35.0'): assert 'Target-Signs.md' in names
    if expected in ('0.1.26.0','0.1.27.0','0.1.28.0','0.1.29.0','0.1.30.0','0.1.31.0','0.1.32.0','0.1.33.0','0.1.34.0','0.1.35.0'): assert 'BMR-Reference-V2.md' in names
    if expected in ('0.1.27.0','0.1.28.0','0.1.29.0','0.1.30.0','0.1.31.0','0.1.32.0','0.1.33.0','0.1.34.0','0.1.35.0'): assert 'BMR-Target-Reference-V1.md' in names
    if expected in ('0.1.28.0','0.1.29.0','0.1.30.0','0.1.31.0','0.1.32.0','0.1.33.0','0.1.34.0','0.1.35.0'): assert 'BMR-Circle-Reference-V1.md' in names
    if expected in ('0.1.29.0','0.1.30.0','0.1.31.0','0.1.32.0','0.1.33.0','0.1.34.0','0.1.35.0'): assert 'BMR-Event-Reference-V1.md' in names
    if expected in ('0.1.30.0','0.1.31.0','0.1.32.0','0.1.33.0','0.1.34.0','0.1.35.0'): assert 'BMR-Bait-Shape-Reference-V1.md' in names
    if expected in ('0.1.31.0','0.1.32.0','0.1.33.0','0.1.34.0','0.1.35.0'): assert 'BMR-Expanded-Tether-Reference.md' in names
    if expected in ('0.1.32.0','0.1.33.0','0.1.34.0','0.1.35.0'): assert 'BMR-Special-Observed-Coverage.md' in names
    assert not any(n.startswith(('Dalamud.', 'FFXIVClientStructs.')) for n in names)
    print('PASS zip CRC/path/required assemblies/version/API15/host dependency isolation')
