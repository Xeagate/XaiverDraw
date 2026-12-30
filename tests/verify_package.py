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
    assert manifest['AssemblyVersion']=='0.1.22.0'
    assert not any(n.startswith(('Dalamud.', 'FFXIVClientStructs.')) for n in names)
    print('PASS zip CRC/path/required assemblies/version/API15/host dependency isolation')
